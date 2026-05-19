using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Nop.Core.Infrastructure;
using Nop.Plugin.Misc.RiderManagement.Services;

namespace Nop.Plugin.Misc.RiderManagement.Infrastructure;

/// <summary>
/// Registers plugin services with the ASP.NET Core dependency injection container.
/// Discovered by nopCommerce startup via INopStartup reflection scan.
/// </summary>
public class NopStartup : INopStartup
{
    /// <summary>
    /// Gets the startup order. Lower values run first.
    /// </summary>
    public int Order => 3000;

    /// <summary>
    /// Registers plugin services into the DI container.
    /// </summary>
    public void ConfigureServices(IServiceCollection services, Microsoft.Extensions.Configuration.IConfiguration configuration)
    {
        services.AddScoped<IRiderService, RiderService>();

        var logger = services.BuildServiceProvider().GetService<ILogger<NopStartup>>();
        logger?.LogInformation("RiderManagementPlugin: Plugin services registered.");
    }

    /// <summary>
    /// Configures the HTTP request pipeline (not used by this plugin).
    /// </summary>
    public void Configure(Microsoft.AspNetCore.Builder.IApplicationBuilder application)
    {
    }
}
