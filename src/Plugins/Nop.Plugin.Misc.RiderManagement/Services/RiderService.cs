using Microsoft.Extensions.Logging;

namespace Nop.Plugin.Misc.RiderManagement.Services;

/// <summary>
/// Implements rider management business logic.
/// </summary>
public class RiderService : IRiderService
{
    private readonly ILogger<RiderService> _logger;

    public RiderService(ILogger<RiderService> logger)
    {
        _logger = logger;
    }

    /// <inheritdoc/>
    public Task<string> GetModuleGreetingAsync()
    {
        _logger.LogInformation("RiderManagementPlugin: RiderService.GetModuleGreetingAsync called.");
        return Task.FromResult("Rider Management module is active.");
    }
}
