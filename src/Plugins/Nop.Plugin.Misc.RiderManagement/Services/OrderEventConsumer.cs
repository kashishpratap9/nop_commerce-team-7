using Nop.Core.Domain.Orders;
using Nop.Services.Common;
using Nop.Services.Events;
using Nop.Services.Orders;
using Nop.Plugin.Misc.RiderManagement.Services;

namespace Nop.Plugin.Misc.RiderManagement.Services;

/// <summary>
/// Listens to nopCommerce order events.
/// When an order moves to Processing status:
///  1. Creates a pending DeliveryOrder record.
///  2. Broadcasts a real-time notification to ALL active, available riders.
/// </summary>
public class OrderEventConsumer : IConsumer<OrderStatusChangedEvent>
{
    #region Fields

    private readonly IAddressService _addressService;
    private readonly IDeliveryOrderService _deliveryOrderService;
    private readonly IRiderNotificationService _notificationService;
    private readonly IOrderService _orderService;

    #endregion

    #region Ctor

    public OrderEventConsumer(
        IAddressService addressService,
        IDeliveryOrderService deliveryOrderService,
        IRiderNotificationService notificationService,
        IOrderService orderService)
    {
        _addressService = addressService;
        _deliveryOrderService = deliveryOrderService;
        _notificationService = notificationService;
        _orderService = orderService;
    }

    #endregion

    #region Methods

    /// <summary>
    /// Fires when any order status changes.
    /// Creates a pending DeliveryOrder and notifies all available riders when
    /// the status becomes Processing.
    /// </summary>
    public async Task HandleEventAsync(OrderStatusChangedEvent eventMessage)
    {
        if (eventMessage?.Order == null)
            return;

        if (eventMessage.Order.OrderStatus != OrderStatus.Processing)
            return;

        var order = eventMessage.Order;

        // 1. Create the pending delivery record (idempotent — skips duplicates)
        await _deliveryOrderService.CreatePendingDeliveryOrderAsync(order.Id);

        // 2. Build notification payload
        var orderTotal = order.OrderTotal.ToString("C");
        var address = order.ShippingAddressId.HasValue
            ? await _addressService.GetAddressByIdAsync(order.ShippingAddressId.Value)
            : null;
        var shippingAddress = address != null
            ? $"{address.Address1}, {address.City}"
            : string.Empty;

        // 3. Broadcast to all active + available riders
        await _notificationService.SendNewOrderToAllAvailableRidersAsync(
            order.Id,
            orderTotal,
            shippingAddress);
    }

    #endregion
}
