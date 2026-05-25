using Microsoft.Extensions.Logging;
using Nop.Core;
using Nop.Data;
using Nop.Plugin.Misc.RiderManagement.Domains;

namespace Nop.Plugin.Misc.RiderManagement.Services;

/// <summary>
/// Implements rider management business logic.
/// </summary>
public class RiderService : IRiderService
{
    #region Fields

    private readonly ILogger<RiderService> _logger;
    private readonly IRepository<Rider> _riderRepository;

    #endregion

    #region Ctor

    public RiderService(
        ILogger<RiderService> logger,
        IRepository<Rider> riderRepository)
    {
        _logger = logger;
        _riderRepository = riderRepository;
    }

    #endregion

    #region Methods

    /// <inheritdoc/>
    public Task<string> GetModuleGreetingAsync()
    {
        _logger.LogInformation("RiderManagementPlugin: RiderService.GetModuleGreetingAsync called.");
        return Task.FromResult("Rider Management module is active.");
    }

    /// <inheritdoc/>
    public async Task<IPagedList<Rider>> GetAllRidersAsync(
        string name = null,
        int statusId = -1,
        int pageIndex = 0,
        int pageSize = int.MaxValue)
    {
        return await _riderRepository.GetAllPagedAsync(query =>
        {
            if (!string.IsNullOrWhiteSpace(name))
                query = query.Where(r => r.Name.Contains(name));

            if (statusId >= 0)
                query = query.Where(r => r.StatusId == statusId);

            return query.OrderBy(r => r.Name);
        }, pageIndex, pageSize);
    }

    /// <inheritdoc/>
    public async Task<Rider> GetRiderByIdAsync(int id)
    {
        return await _riderRepository.GetByIdAsync(id);
    }

    /// <inheritdoc/>
    public async Task InsertRiderAsync(Rider rider)
    {
        ArgumentNullException.ThrowIfNull(rider);
        await _riderRepository.InsertAsync(rider);
    }

    /// <inheritdoc/>
    public async Task UpdateRiderAsync(Rider rider)
    {
        ArgumentNullException.ThrowIfNull(rider);
        await _riderRepository.UpdateAsync(rider);
    }

    /// <inheritdoc/>
    public async Task DeleteRiderAsync(Rider rider)
    {
        ArgumentNullException.ThrowIfNull(rider);
        await _riderRepository.DeleteAsync(rider);
    }

    #endregion
}
