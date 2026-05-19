using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Nop.Web.Framework.Mvc.Routing;

namespace Nop.Plugin.Misc.RiderManagement.Infrastructure;

/// <summary>
/// Registers plugin-specific routes with ASP.NET Core endpoint routing.
/// </summary>
public class RouteProvider : IRouteProvider
{
    /// <summary>
    /// Gets the route provider priority. Higher values are registered first.
    /// </summary>
    public int Priority => 0;

    /// <summary>
    /// Registers plugin routes.
    /// </summary>
    public void RegisterRoutes(IEndpointRouteBuilder endpointRouteBuilder)
    {
        endpointRouteBuilder.MapControllerRoute(
            name: RiderManagementDefaults.ConfigureRouteName,
            pattern: "Admin/RiderManagement/Configure",
            defaults: new { controller = "RiderManagement", action = "Configure", area = "Admin" });
    }
}
