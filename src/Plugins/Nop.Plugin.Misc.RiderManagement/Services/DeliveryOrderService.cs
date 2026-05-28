using Nop.Data;
using Nop.Plugin.Misc.RiderManagement.Domains;

namespace Nop.Plugin.Misc.RiderManagement.Services;

/// <summary>
/// Implements delivery order business logic.
/// Enforces: one active rider per order, IsAvailable check, no duplicate mappings.
/// </summary>
public class DeliveryOrderService : IDeliveryOrderService
{
    #region Fields

    private readonly IRepository<DeliveryOrder> _deliveryOrderRepository;
    private readonly IRepository<Rider> _riderRepository;

    #endregion

    #region Ctor

    public DeliveryOrderService(
        IRepository<DeliveryOrder> deliveryOrderRepository,
        IRepository<Rider> riderRepository)
    {
        _deliveryOrderRepository = deliveryOrderRepository;
        _riderRepository = riderRepository;
    }

    #endregion

    #region Methods

    /// <inheritdoc/>
    public async Task CreatePendingDeliveryOrderAsync(int orderId)
    {
        // Prevent duplicate — one delivery record per order
        var existing = await GetDeliveryOrderByOrderIdAsync(orderId);
        if (existing != null)
            return;

        await _deliveryOrderRepository.InsertAsync(new DeliveryOrder
        {
            OrderId = orderId,
            RiderId = null,
            Status = DeliveryOrderStatus.Pending,
            CreatedOnUtc = DateTime.UtcNow
        });
    }

    /// <inheritdoc/>
    public async Task<DeliveryOrder> AssignRiderAsync(int orderId, int riderId)
    {
        // Validate rider exists and is available
        var rider = await _riderRepository.GetByIdAsync(riderId)
            ?? throw new ArgumentException($"Rider with ID {riderId} does not exist.");

        if (!rider.IsAvailable)
            throw new InvalidOperationException($"Rider '{rider.Name}' (ID: {riderId}) is not available for assignment.");

        // Get or create delivery order record
        var deliveryOrder = await GetDeliveryOrderByOrderIdAsync(orderId);

        // Race-condition guard: if another rider already accepted this order, reject.
        if (deliveryOrder != null &&
            deliveryOrder.Status == DeliveryOrderStatus.Assigned &&
            deliveryOrder.RiderId.HasValue)
        {
            throw new InvalidOperationException(
                $"Order {orderId} has already been accepted by rider {deliveryOrder.RiderId}.");
        }

        if (deliveryOrder == null)
        {
            // First assignment — create the record
            deliveryOrder = new DeliveryOrder
            {
                OrderId = orderId,
                RiderId = riderId,
                Status = DeliveryOrderStatus.Assigned,
                CreatedOnUtc = DateTime.UtcNow,
                AssignedAtUtc = DateTime.UtcNow
            };
            await _deliveryOrderRepository.InsertAsync(deliveryOrder);
        }
        else
        {
            // Pending → Assigned
            deliveryOrder.RiderId = riderId;
            deliveryOrder.Status = DeliveryOrderStatus.Assigned;
            deliveryOrder.AssignedAtUtc = DateTime.UtcNow;
            await _deliveryOrderRepository.UpdateAsync(deliveryOrder);
        }

        // Mark rider as unavailable so they don't receive new orders while on a delivery
        rider.IsAvailable = false;
        await _riderRepository.UpdateAsync(rider);

        return deliveryOrder;
    }

    /// <inheritdoc/>
    public async Task<DeliveryOrder> GetDeliveryOrderByOrderIdAsync(int orderId)
    {
        var results = await _deliveryOrderRepository.GetAllAsync(
            query => query.Where(d => d.OrderId == orderId));
        return results.FirstOrDefault();
    }

    /// <inheritdoc/>
    public async Task<IList<DeliveryOrder>> GetDeliveryOrdersByRiderIdAsync(int riderId)
    {
        return await _deliveryOrderRepository.GetAllAsync(
            query => query.Where(d => d.RiderId == riderId)
                          .OrderByDescending(d => d.CreatedOnUtc));
    }

    /// <inheritdoc/>
    public async Task<DeliveryOrder> GetDeliveryOrderByIdAsync(int id)
    {
        return await _deliveryOrderRepository.GetByIdAsync(id);
    }

    #endregion
}
