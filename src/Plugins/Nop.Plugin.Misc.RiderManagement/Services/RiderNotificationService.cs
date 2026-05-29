using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Logging;
using Nop.Plugin.Misc.RiderManagement.Domains;
using Nop.Plugin.Misc.RiderManagement.Hubs;
using Nop.Plugin.Misc.RiderManagement.Services;

namespace Nop.Plugin.Misc.RiderManagement.Services;

/// <summary>
/// Broadcasts real-time push notifications to all available riders via SignalR.
/// Implements exponential-backoff retry (up to 3 attempts) per rider group so
/// transient hub failures do not silently drop notifications.
/// </summary>
public class RiderNotificationService : IRiderNotificationService
{
    #region Fields

    private const int MaxRetries = 3;
    private static readonly TimeSpan[] RetryDelays =
    [
        TimeSpan.FromSeconds(1),
        TimeSpan.FromSeconds(3),
        TimeSpan.FromSeconds(7)
    ];

    private readonly IDeliveryOrderService _deliveryOrderService;
    private readonly IHubContext<RiderNotificationHub> _hubContext;
    private readonly IRiderService _riderService;
    private readonly ILogger<RiderNotificationService> _logger;

    #endregion

    #region Ctor

    public RiderNotificationService(
        IDeliveryOrderService deliveryOrderService,
        IHubContext<RiderNotificationHub> hubContext,
        IRiderService riderService,
        ILogger<RiderNotificationService> logger)
    {
        _deliveryOrderService = deliveryOrderService;
        _hubContext = hubContext;
        _riderService = riderService;
        _logger = logger;
    }

    #endregion

    #region Methods

    /// <inheritdoc/>
    public async Task SendNewOrderToAllAvailableRidersAsync(
        int orderId,
        string orderTotal,
        string shippingAddress,
        string deliveryCity,
        string customerName,
        string customerPhone)
    {
        // Get all active, available riders
        var riders = await _riderService.GetAllRidersAsync(statusId: (int)RiderStatus.Active);
        var availableRiders = riders.Where(r => r.IsAvailable).ToList();

        // Filter by location: notify riders whose CurrentLocation matches the delivery city.
        // Riders with an empty/null CurrentLocation are excluded from city match but used as fallback
        // only when no city-matched riders exist (prevents them from "stealing" notifications from
        // riders who actually have a matching city).
        if (!string.IsNullOrWhiteSpace(deliveryCity))
        {
            var cityMatched = availableRiders
                .Where(r => !string.IsNullOrWhiteSpace(r.CurrentLocation) &&
                            (r.CurrentLocation.Contains(deliveryCity, StringComparison.OrdinalIgnoreCase) ||
                             deliveryCity.Contains(r.CurrentLocation, StringComparison.OrdinalIgnoreCase)))
                .ToList();

            // Use city-matched riders; only fall back to all available if nobody matched.
            if (cityMatched.Count > 0)
                availableRiders = cityMatched;
        }

        if (availableRiders.Count == 0)
        {
            _logger.LogInformation(
                "RiderNotification: no available riders to notify for orderId={OrderId}.", orderId);
            return;
        }

        // Sort by fewest active (Assigned) delivery orders — give priority to less-busy riders.
        var riderActiveOrderCounts = new Dictionary<int, int>();
        foreach (var rider in availableRiders)
        {
            var riderOrders = await _deliveryOrderService.GetDeliveryOrdersByRiderIdAsync(rider.Id);
            riderActiveOrderCounts[rider.Id] = riderOrders.Count(o => o.Status == DeliveryOrderStatus.Assigned);
        }
        availableRiders = availableRiders
            .OrderBy(r => riderActiveOrderCounts[r.Id])
            .ToList();

        _logger.LogInformation(
            "RiderNotification: notifying {Count} rider(s) in city '{City}' for orderId={OrderId}.",
            availableRiders.Count, deliveryCity, orderId);

        var tasks = availableRiders.Select(rider =>
            SendToRiderWithRetryAsync(rider.CustomerId, orderId, orderTotal, shippingAddress, customerName, customerPhone));

        await Task.WhenAll(tasks);
    }

    #endregion

    #region Helpers

    private async Task SendToRiderWithRetryAsync(
        int riderCustomerId,
        int orderId,
        string orderTotal,
        string shippingAddress,
        string customerName,
        string customerPhone)
    {
        var groupName = RiderNotificationHub.GetGroupName(riderCustomerId);
        var payload = new
        {
            notificationId = $"order-{orderId}",   // same id for all riders → each deduplicates per-browser
            orderId,
            orderTotal,
            shippingAddress,
            customerName,
            customerPhone,
            sentAtUtc = DateTime.UtcNow
        };

        for (var attempt = 1; attempt <= MaxRetries; attempt++)
        {
            try
            {
                await _hubContext.Clients
                    .Group(groupName)
                    .SendAsync("NewOrderAvailable", payload);

                _logger.LogInformation(
                    "RiderNotification: notified customerId={CustomerId} for orderId={OrderId} (attempt {Attempt}).",
                    riderCustomerId, orderId, attempt);
                return;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex,
                    "RiderNotification: attempt {Attempt}/{Max} failed for customerId={CustomerId}, orderId={OrderId}.",
                    attempt, MaxRetries, riderCustomerId, orderId);

                if (attempt < MaxRetries)
                    await Task.Delay(RetryDelays[attempt - 1]);
            }
        }

        _logger.LogError(
            "RiderNotification: all {Max} attempts exhausted for customerId={CustomerId}, orderId={OrderId}.",
            MaxRetries, riderCustomerId, orderId);
    }

    #endregion
}
