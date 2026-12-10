using Microsoft.AspNetCore.Mvc;
using Nop.Plugin.Payments.PayTr.Models;
using Nop.Web.Framework.Components;

namespace Nop.Plugin.Payments.PayTr.Components;

public class PaymentPayTrViewComponent : NopViewComponent
{
    public IViewComponentResult Invoke()
    {
        return View("~/Plugins/Payments.PayTr/Views/PaymentInfo.cshtml", new PaymentInfoModel());
    }
}
