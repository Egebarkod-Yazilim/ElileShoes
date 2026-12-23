using Microsoft.AspNetCore.Mvc;
using Nop.Core;
using Nop.Services.Configuration;
using Nop.Web.Framework.Components;

namespace Nop.Plugin.Payments.BankTransfer.Components;

public class BankTransferPaymentInfoViewComponent : NopViewComponent
{
    private readonly ISettingService _settingService;
    private readonly IStoreContext _storeContext;

    public BankTransferPaymentInfoViewComponent(ISettingService settingService, IStoreContext storeContext)
    {
        _settingService = settingService;
        _storeContext = storeContext;
    }

    public async Task<IViewComponentResult> InvokeAsync()
    {
        var store = await _storeContext.GetCurrentStoreAsync();
        var settings = await _settingService.LoadSettingAsync<BankTransferPaymentSettings>(store.Id);
        return View("~/Plugins/Payments.BankTransfer/Views/PaymentInfo.cshtml", BankTransferPaymentInfoModel.Create(settings));
    }
}

public class BankTransferPaymentInfoModel
{
    public IList<BankTransferAccountModel> Accounts { get; set; } = [];

    public static BankTransferPaymentInfoModel Create(BankTransferPaymentSettings settings) => new()
    {
        Accounts =
        [
            new BankTransferAccountModel
            {
                BankName = settings.FirstBankName,
                AccountHolder = settings.KuveytTurkAccountHolder,
                Iban = settings.KuveytTurkIban
            },
            .. (string.IsNullOrWhiteSpace(settings.SecondBankName) || string.IsNullOrWhiteSpace(settings.DenizBankIban) || string.IsNullOrWhiteSpace(settings.DenizBankAccountHolder)
                ? Array.Empty<BankTransferAccountModel>()
                : new[] { new BankTransferAccountModel
                {
                    BankName = settings.SecondBankName,
                    AccountHolder = settings.DenizBankAccountHolder,
                    Iban = settings.DenizBankIban
                } })
        ]
    };
}

public class BankTransferAccountModel
{
    public string BankName { get; set; }
    public string AccountHolder { get; set; }
    public string Iban { get; set; }
}
