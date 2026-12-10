using Microsoft.AspNetCore.Mvc;
using Nop.Plugin.Misc.TrendyolImport.Services;
using Nop.Services.Security;
using Nop.Web.Framework.Components;

namespace Nop.Plugin.Misc.TrendyolImport.Components;

public class TrendyolImportButtonViewComponent : NopViewComponent
{
    private readonly IPermissionService _permissionService;
    private readonly TrendyolProductImportJobQueue _jobQueue;

    public TrendyolImportButtonViewComponent(IPermissionService permissionService, TrendyolProductImportJobQueue jobQueue)
    {
        _permissionService = permissionService;
        _jobQueue = jobQueue;
    }

    public async Task<IViewComponentResult> InvokeAsync(string widgetZone, object additionalData)
    {
        if (!await _permissionService.AuthorizeAsync(StandardPermission.Catalog.PRODUCTS_IMPORT_EXPORT))
            return Content(string.Empty);

        return View("~/Plugins/Misc.TrendyolImport/Views/ProductListButton.cshtml", _jobQueue.GetCurrent());
    }
}
