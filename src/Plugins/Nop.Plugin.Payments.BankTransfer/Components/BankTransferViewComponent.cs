using Microsoft.AspNetCore.Mvc;
using Nop.Core;
using Nop.Plugin.Payments.BankTransfer.Models;
using Nop.Services.Localization;
using Nop.Web.Framework.Components;

namespace Nop.Plugin.Payments.BankTransfer.Components;

public class BankTransferViewComponent : NopViewComponent
{
    protected readonly BankTransferPaymentSettings _bankTransferPaymentSettings;
    protected readonly ILocalizationService _localizationService;
    protected readonly IStoreContext _storeContext;
    protected readonly IWorkContext _workContext;

    public BankTransferViewComponent(BankTransferPaymentSettings bankTransferPaymentSettings,
        ILocalizationService localizationService,
        IStoreContext storeContext,
        IWorkContext workContext)
    {
        _bankTransferPaymentSettings = bankTransferPaymentSettings;
        _localizationService = localizationService;
        _storeContext = storeContext;
        _workContext = workContext;
    }

    /// <returns>A task that represents the asynchronous operation</returns>
    public async Task<IViewComponentResult> InvokeAsync()
    {
        var store = await _storeContext.GetCurrentStoreAsync();
        var languageId = (await _workContext.GetWorkingLanguageAsync()).Id;

        var model = new PaymentInfoModel
        {
            DescriptionText = await _localizationService.GetLocalizedSettingAsync(_bankTransferPaymentSettings,
                x => x.DescriptionText, languageId, store.Id),
            BankName = _bankTransferPaymentSettings.BankName,
            AccountHolder = _bankTransferPaymentSettings.AccountHolder,
            Iban = _bankTransferPaymentSettings.Iban,
            BranchCode = _bankTransferPaymentSettings.BranchCode,
            BankNameLabel = await _localizationService.GetResourceAsync("Plugins.Payments.BankTransfer.Fields.Bank"),
            AccountHolderLabel = await _localizationService.GetResourceAsync("Plugins.Payments.BankTransfer.Fields.AccountHolder"),
            IbanLabel = await _localizationService.GetResourceAsync("Plugins.Payments.BankTransfer.Fields.Iban"),
            BranchCodeLabel = await _localizationService.GetResourceAsync("Plugins.Payments.BankTransfer.Fields.Branch")
        };

        return View("~/Plugins/Payments.BankTransfer/Views/PaymentInfo.cshtml", model);
    }
}
