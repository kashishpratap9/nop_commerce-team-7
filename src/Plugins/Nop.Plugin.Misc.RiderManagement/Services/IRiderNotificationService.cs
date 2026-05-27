namespace Nop.Plugin.Misc.RiderManagement.Services;

/// <summary>
/// Defines the contract for sending push notifications to riders.
/// </summary>
public interface IRiderNotificationService
{
    /// <summary>
    /// Broadcasts a new-order notification to ALL active and available riders
    /// who are currently connected. Called as soon as an order reaches Processing status.
    /// </summary>
    /// <param name="orderId">The nopCommerce Order identifier.</param>
    /// <param name="orderTotal">The formatted order total string (e.g. "$25.00").</param>
    /// <param name="shippingAddress">A short delivery address string.</param>
    Task SendNewOrderToAllAvailableRidersAsync(int orderId, string orderTotal, string shippingAddress);
}
