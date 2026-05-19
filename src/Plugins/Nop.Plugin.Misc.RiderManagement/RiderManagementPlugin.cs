using Microsoft.Extensions.Logging;
using Nop.Services.Localization;
using Nop.Services.Plugins;

namespace Nop.Plugin.Misc.RiderManagement;

/// <summary>
/// Main plugin class for Rider Management.
/// Handles installation, uninstallation, and plugin metadata.
/// </summary>
public class RiderManagementPlugin : BasePlugin
{
    #region Fields

    private readonly ILocalizationService _localizationService;
    private readonly ILogger<RiderManagementPlugin> _logger;

    #endregion

    #region Ctor

    public RiderManagementPlugin(
        ILocalizationService localizationService,
        ILogger<RiderManagementPlugin> logger)
    {
        _localizationService = localizationService;
        _logger = logger;

        _logger.LogInformation("RiderManagementPlugin: Plugin initialized.");
    }

    #endregion

    #region Methods

    /// <summary>
    /// Gets the admin configuration page URL.
    /// </summary>
    public override string GetConfigurationPageUrl()
    {
        return $"/Admin/RiderManagement/Configure";
    }

    /// <summary>
    /// Installs the plugin: registers localization resources and logs success.
    /// </summary>
    public override async Task InstallAsync()
    {
        await _localizationService.AddOrUpdateLocaleResourceAsync(new Dictionary<string, string>
        {
            [$"{RiderManagementDefaults.LocaleResourcePrefix}.Configure"] = "Configure",
            [$"{RiderManagementDefaults.LocaleResourcePrefix}.Menu.Title"] = "Rider Management",
            [$"{RiderManagementDefaults.LocaleResourcePrefix}.Admin.Title"] = "Rider Management",
            [$"{RiderManagementDefaults.LocaleResourcePrefix}.Admin.Description"] = "Manage delivery riders for quick commerce operations.",
        });

        _logger.LogInformation("RiderManagementPlugin: Plugin installed successfully.");

        await base.InstallAsync();
    }

    /// <summary>
    /// Uninstalls the plugin: removes localization resources and logs success.
    /// </summary>
    public override async Task UninstallAsync()
    {
        await _localizationService.DeleteLocaleResourcesAsync(RiderManagementDefaults.LocaleResourcePrefix);

        _logger.LogInformation("RiderManagementPlugin: Plugin uninstalled successfully.");

        await base.UninstallAsync();
    }

    #endregion
}
