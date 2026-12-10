using Microsoft.AspNetCore.Mvc;
using Nop.Web.Framework.Mvc.Filters;
using Nop.Web.Services;

namespace Nop.Web.Controllers;

[AutoValidateAntiforgeryToken]
public class DYSHOESSpinWheelController : BasePublicController
{
    readonly IDYSHOESSpinWheelService _spinWheelService;

    public DYSHOESSpinWheelController(IDYSHOESSpinWheelService spinWheelService)
    {
        _spinWheelService = spinWheelService;
    }

    [HttpPost]
    public async Task<IActionResult> Spin(string fullName, string phone, bool marketingConsent, bool kvkkAccepted)
    {
        var result = await _spinWheelService.SpinAsync(fullName, phone, marketingConsent, kvkkAccepted);
        return Json(new
        {
            success = result.Success,
            alreadyClaimed = result.AlreadyClaimed,
            message = result.Message,
            sliceIndex = result.SliceIndex,
            label = result.Label
        });
    }
}
