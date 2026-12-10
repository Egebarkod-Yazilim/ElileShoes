using Microsoft.AspNetCore.Mvc;
using Nop.Core;
using Nop.Plugin.Payments.CashOnDeliveryCash.Models;
using Nop.Services.Localization;
using Nop.Web.Framework.Components;

namespace Nop.Plugin.Payments.CashOnDeliveryCash.Components;

public class CashOnDeliveryCashViewComponent : NopViewComponent
{
    protected readonly CashOnDeliveryCashPaymentSettings _cashOnDeliveryCashPaymentSettings;
    protected readonly ILocalizationService _localizationService;
    protected readonly IStoreContext _storeContext;
    protected readonly IWorkContext _workContext;

    public CashOnDeliveryCashViewComponent(CashOnDeliveryCashPaymentSettings cashOnDeliveryCashPaymentSettings,
        ILocalizationService localizationService,
        IStoreContext storeContext,
        IWorkContext workContext)
    {
        _cashOnDeliveryCashPaymentSettings = cashOnDeliveryCashPaymentSettings;
        _localizationService = localizationService;
        _storeContext = storeContext;
        _workContext = workContext;
    }

    /// <returns>A task that represents the asynchronous operation</returns>
    public async Task<IViewComponentResult> InvokeAsync()
    {
        var store = await _storeContext.GetCurrentStoreAsync();

        var model = new PaymentInfoModel
        {
            DescriptionText = await _localizationService.GetLocalizedSettingAsync(_cashOnDeliveryCashPaymentSettings,
                x => x.DescriptionText, (await _workContext.GetWorkingLanguageAsync()).Id, store.Id)
        };

        return View("~/Plugins/Payments.CashOnDeliveryCash/Views/PaymentInfo.cshtml", model);
    }
}
