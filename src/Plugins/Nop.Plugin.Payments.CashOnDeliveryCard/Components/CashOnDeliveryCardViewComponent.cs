using Microsoft.AspNetCore.Mvc;
using Nop.Core;
using Nop.Plugin.Payments.CashOnDeliveryCard.Models;
using Nop.Services.Localization;
using Nop.Web.Framework.Components;

namespace Nop.Plugin.Payments.CashOnDeliveryCard.Components;

public class CashOnDeliveryCardViewComponent : NopViewComponent
{
    protected readonly CashOnDeliveryCardPaymentSettings _cashOnDeliveryCardPaymentSettings;
    protected readonly ILocalizationService _localizationService;
    protected readonly IStoreContext _storeContext;
    protected readonly IWorkContext _workContext;

    public CashOnDeliveryCardViewComponent(CashOnDeliveryCardPaymentSettings cashOnDeliveryCardPaymentSettings,
        ILocalizationService localizationService,
        IStoreContext storeContext,
        IWorkContext workContext)
    {
        _cashOnDeliveryCardPaymentSettings = cashOnDeliveryCardPaymentSettings;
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
            DescriptionText = await _localizationService.GetLocalizedSettingAsync(_cashOnDeliveryCardPaymentSettings,
                x => x.DescriptionText, (await _workContext.GetWorkingLanguageAsync()).Id, store.Id)
        };

        return View("~/Plugins/Payments.CashOnDeliveryCard/Views/PaymentInfo.cshtml", model);
    }
}
