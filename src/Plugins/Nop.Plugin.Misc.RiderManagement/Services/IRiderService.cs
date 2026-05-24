using Nop.Core;
using Nop.Plugin.Misc.RiderManagement.Domains;

namespace Nop.Plugin.Misc.RiderManagement.Services;

/// <summary>
/// Defines rider management operations.
/// </summary>
public interface IRiderService
{
    /// <summary>
    /// Gets a greeting message for the rider management module.
    /// </summary>
    Task<string> GetModuleGreetingAsync();

    /// <summary>
    /// Gets a paged list of riders, optionally filtered by name and/or status.
    /// </summary>
    Task<IPagedList<Rider>> GetAllRidersAsync(string name = null, int statusId = -1, int pageIndex = 0, int pageSize = int.MaxValue);

    /// <summary>
    /// Gets a rider by its identifier.
    /// </summary>
    Task<Rider> GetRiderByIdAsync(int id);

    /// <summary>
    /// Inserts a new rider.
    /// </summary>
    Task InsertRiderAsync(Rider rider);

    /// <summary>
    /// Updates an existing rider.
    /// </summary>
    Task UpdateRiderAsync(Rider rider);

    /// <summary>
    /// Deletes a rider.
    /// </summary>
    Task DeleteRiderAsync(Rider rider);
}
