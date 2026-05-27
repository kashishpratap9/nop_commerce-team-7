using System.Reflection;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Nop.Data.Migrations;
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
        services.AddSignalR();
        services.AddScoped<IRiderService, RiderService>();
        services.AddScoped<IDeliveryOrderService, DeliveryOrderService>();
        services.AddScoped<IRiderNotificationService, RiderNotificationService>();
    }

    /// <summary>
    /// Configures the HTTP request pipeline (not used by this plugin).
    /// </summary>
    public void Configure(Microsoft.AspNetCore.Builder.IApplicationBuilder application)
    {
        using var scope = application.ApplicationServices.CreateScope();
        var logger = scope.ServiceProvider.GetService<ILogger<NopStartup>>();

        try
        {
            var migrationManager = scope.ServiceProvider.GetRequiredService<IMigrationManager>();
            migrationManager.ApplyUpMigrations(Assembly.GetExecutingAssembly(), MigrationProcessType.NoMatter);
        }
        catch (Exception exception)
        {
            logger?.LogError(exception, "RiderManagementPlugin: Failed to apply startup migrations.");
        }
    }
}
