using Nop.Core;

namespace Nop.Plugin.Misc.RiderManagement.Domains;

/// <summary>
/// Represents a delivery rider
/// </summary>
public class Rider : BaseEntity
{
    /// <summary>
    /// Gets or sets the rider's full name
    /// </summary>
    public string Name { get; set; }

    /// <summary>
    /// Gets or sets the rider's phone number
    /// </summary>
    public string Phone { get; set; }

    /// <summary>
    /// Gets or sets the rider's email address
    /// </summary>
    public string Email { get; set; }

    /// <summary>
    /// Gets or sets the status identifier (Active=0, Inactive=1)
    /// </summary>
    public int StatusId { get; set; }

    /// <summary>
    /// Gets or sets the rider status enum (mapped to StatusId)
    /// </summary>
    public RiderStatus Status
    {
        get => (RiderStatus)StatusId;
        set => StatusId = (int)value;
    }

    /// <summary>
    /// Gets or sets a value indicating whether the rider is currently online/connected
    /// </summary>
    public bool IsOnline { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the rider is available for new assignments.
    /// Must be true for a rider to be assigned to an order.
    /// </summary>
    public bool IsAvailable { get; set; }

    /// <summary>
    /// Gets or sets the associated nopCommerce customer identifier
    /// </summary>
    public int CustomerId { get; set; }
}
