using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Nop.Core;
using Nop.Plugin.Payments.BankTransfer.Models;
using Nop.Services.Configuration;
using Nop.Services.Localization;
using Nop.Services.Messages;
using Nop.Services.Security;
using Nop.Web.Framework;
using Nop.Web.Framework.Controllers;
using Nop.Web.Framework.Mvc.Filters;

namespace Nop.Plugin.Payments.BankTransfer.Controllers;

[AuthorizeAdmin]
[Area(AreaNames.ADMIN)]
[AutoValidateAntiforgeryToken]
public class PaymentBankTransferController : BasePaymentController
{
    private readonly ILocalizationService _localizationService;
    private readonly INotificationService _notificationService;
    private readonly ISettingService _settingService;

    public PaymentBankTransferController(
        ILocalizationService localizationService,
        INotificationService notificationService,
        ISettingService settingService)
    {
        _localizationService = localizationService;
        _notificationService = notificationService;
        _settingService = settingService;
    }

    [CheckPermission(StandardPermission.Configuration.MANAGE_PAYMENT_METHODS)]
    public async Task<IActionResult> Configure()
    {
        var settings = await _settingService.LoadSettingAsync<BankTransferPaymentSettings>();
        var model = new ConfigurationModel
        {
            FirstBankName = settings.FirstBankName,
            SecondBankName = settings.SecondBankName,
            KuveytTurkIban = settings.KuveytTurkIban,
            KuveytTurkAccountHolder = settings.KuveytTurkAccountHolder,
            DenizBankIban = settings.DenizBankIban,
            DenizBankAccountHolder = settings.DenizBankAccountHolder
        };

        return View("~/Plugins/Payments.BankTransfer/Views/Configure.cshtml", model);
    }

    [HttpPost]
    [CheckPermission(StandardPermission.Configuration.MANAGE_PAYMENT_METHODS)]
    public async Task<IActionResult> Configure(ConfigurationModel model)
    {
        if (!ModelState.IsValid)
            return View("~/Plugins/Payments.BankTransfer/Views/Configure.cshtml", model);

        var settings = await _settingService.LoadSettingAsync<BankTransferPaymentSettings>();
        settings.FirstBankName = model.FirstBankName.Trim();
        settings.SecondBankName = model.SecondBankName?.Trim() ?? string.Empty;
        settings.KuveytTurkIban = model.KuveytTurkIban.Trim();
        settings.KuveytTurkAccountHolder = model.KuveytTurkAccountHolder.Trim();
        settings.DenizBankIban = model.DenizBankIban?.Trim() ?? string.Empty;
        settings.DenizBankAccountHolder = model.DenizBankAccountHolder?.Trim() ?? string.Empty;

        await _settingService.SaveSettingAsync(settings);
        await _settingService.ClearCacheAsync();
        _notificationService.SuccessNotification(await _localizationService.GetResourceAsync("Admin.Plugins.Saved"));

        return await Configure();
    }
}
