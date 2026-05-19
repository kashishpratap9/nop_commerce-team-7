using Microsoft.AspNetCore.Mvc;
using Nop.Plugin.Misc.RiderManagement.Models;
using Nop.Plugin.Misc.RiderManagement.Services;
using Nop.Services.Security;
using Nop.Web.Framework;
using Nop.Web.Framework.Controllers;
using Nop.Web.Framework.Mvc.Filters;

namespace Nop.Plugin.Misc.RiderManagement.Controllers;

[AuthorizeAdmin]
[Area(AreaNames.ADMIN)]
[AutoValidateAntiforgeryToken]
public class RiderManagementController : BasePluginController
{
    #region Fields

    private readonly IPermissionService _permissionService;
    private readonly IRiderService _riderService;

    #endregion

    #region Ctor

    public RiderManagementController(
        IPermissionService permissionService,
        IRiderService riderService)
    {
        _permissionService = permissionService;
        _riderService = riderService;
    }

    #endregion

    #region Methods

    public async Task<IActionResult> Configure()
    {
        if (!await _permissionService.AuthorizeAsync(StandardPermission.Configuration.MANAGE_PLUGINS))
            return AccessDeniedView();

        var status = await _riderService.GetModuleGreetingAsync();

        var model = new ConfigurationModel
        {
            ModuleStatus = status
        };

        return View("~/Plugins/Misc.RiderManagement/Views/Configure.cshtml", model);
    }

    #endregion
}
