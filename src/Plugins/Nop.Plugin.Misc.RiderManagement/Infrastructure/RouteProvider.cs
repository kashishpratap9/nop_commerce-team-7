using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Nop.Web.Framework;
using Nop.Web.Framework.Mvc.Routing;
using Nop.Plugin.Misc.RiderManagement.Hubs;

namespace Nop.Plugin.Misc.RiderManagement.Infrastructure;

/// <summary>
/// Registers plugin-specific routes with ASP.NET Core endpoint routing.
/// </summary>
public class RouteProvider : IRouteProvider
{
    /// <summary>
    /// Gets the route provider priority. Higher values are registered first.
    /// </summary>
    public int Priority => 100;

    /// <summary>
    /// Registers plugin routes.
    /// </summary>
    public void RegisterRoutes(IEndpointRouteBuilder endpointRouteBuilder)
    {
        endpointRouteBuilder.MapControllerRoute(
            name: RiderManagementDefaults.ConfigureRouteName,
            pattern: "Admin/RiderManagement/Configure",
            defaults: new { controller = "RiderManagement", action = "Configure", area = AreaNames.ADMIN });

        endpointRouteBuilder.MapControllerRoute(
            name: RiderManagementDefaults.RiderListRouteName,
            pattern: "Admin/RiderManagement/List",
            defaults: new { controller = "RiderManagement", action = "List", area = AreaNames.ADMIN });

        endpointRouteBuilder.MapControllerRoute(
            name: RiderManagementDefaults.RiderCreateRouteName,
            pattern: "Admin/RiderManagement/Create",
            defaults: new { controller = "RiderManagement", action = "Create", area = AreaNames.ADMIN });

        endpointRouteBuilder.MapControllerRoute(
            name: RiderManagementDefaults.RiderEditRouteName,
            pattern: "Admin/RiderManagement/Edit/{id:int}",
            defaults: new { controller = "RiderManagement", action = "Edit", area = AreaNames.ADMIN });

        endpointRouteBuilder.MapControllerRoute(
            name: RiderManagementDefaults.RiderDeleteRouteName,
            pattern: "Admin/RiderManagement/Delete/{id:int}",
            defaults: new { controller = "RiderManagement", action = "Delete", area = AreaNames.ADMIN });

        // Delivery Order API routes
        endpointRouteBuilder.MapControllerRoute(
            name: RiderManagementDefaults.DeliveryAssignRouteName,
            pattern: "Admin/DeliveryOrder/Assign",
            defaults: new { controller = "DeliveryOrder", action = "Assign", area = AreaNames.ADMIN });

        endpointRouteBuilder.MapControllerRoute(
            name: RiderManagementDefaults.DeliveryByOrderRouteName,
            pattern: "Admin/DeliveryOrder/ByOrder/{orderId:int}",
            defaults: new { controller = "DeliveryOrder", action = "ByOrder", area = AreaNames.ADMIN });

        endpointRouteBuilder.MapControllerRoute(
            name: RiderManagementDefaults.DeliveryByRiderRouteName,
            pattern: "Admin/DeliveryOrder/ByRider/{riderId:int}",
            defaults: new { controller = "DeliveryOrder", action = "ByRider", area = AreaNames.ADMIN });

        // Rider dashboard (no-admin area, accessible to logged-in riders)
        endpointRouteBuilder.MapControllerRoute(
            name: RiderManagementDefaults.RiderDashboardRouteName,
            pattern: "rider/dashboard",
            defaults: new { controller = "RiderDashboard", action = "Index" });

        // SignalR hub
        endpointRouteBuilder.MapHub<RiderNotificationHub>(RiderManagementDefaults.RiderNotificationHubPath);
    }
}
