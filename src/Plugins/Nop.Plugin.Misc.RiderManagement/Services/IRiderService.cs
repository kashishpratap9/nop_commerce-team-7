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
}
