using Nop.Core.Domain.Orders;
using Nop.Services.Events;
using Nop.Plugin.Misc.RiderManagement.Services;

namespace Nop.Plugin.Misc.RiderManagement.Services;

/// <summary>
/// Listens to nopCommerce order events and automatically creates a
/// pending DeliveryOrder record when an order moves to Processing status.
/// </summary>
public class OrderEventConsumer : IConsumer<OrderStatusChangedEvent>
{
    #region Fields

    private readonly IDeliveryOrderService _deliveryOrderService;

    #endregion

    #region Ctor

    public OrderEventConsumer(IDeliveryOrderService deliveryOrderService)
    {
        _deliveryOrderService = deliveryOrderService;
    }

    #endregion

    #region Methods

    /// <summary>
    /// Fires when any order status changes.
    /// Creates a pending DeliveryOrder when status becomes Processing.
    /// </summary>
    public async Task HandleEventAsync(OrderStatusChangedEvent eventMessage)
    {
        if (eventMessage?.Order == null)
            return;

        if (eventMessage.Order.OrderStatus == OrderStatus.Processing)
            await _deliveryOrderService.CreatePendingDeliveryOrderAsync(eventMessage.Order.Id);
    }

    #endregion
}
