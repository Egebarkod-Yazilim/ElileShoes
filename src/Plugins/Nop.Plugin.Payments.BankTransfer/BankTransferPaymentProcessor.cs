using Microsoft.AspNetCore.Http;
using Nop.Core;
using Nop.Core.Domain.Orders;
using Nop.Core.Domain.Payments;
using Nop.Plugin.Payments.BankTransfer.Components;
using Nop.Services.Configuration;
using Nop.Services.Localization;
using Nop.Services.Orders;
using Nop.Services.Payments;
using Nop.Services.Plugins;

namespace Nop.Plugin.Payments.BankTransfer;

/// <summary>
/// Bank transfer payment processor
/// </summary>
public class BankTransferPaymentProcessor : BasePlugin, IPaymentMethod
{
    #region Fields

    protected readonly BankTransferPaymentSettings _bankTransferPaymentSettings;
    protected readonly ILocalizationService _localizationService;
    protected readonly IOrderTotalCalculationService _orderTotalCalculationService;
    protected readonly ISettingService _settingService;
    protected readonly IWebHelper _webHelper;

    #endregion

    #region Ctor

    public BankTransferPaymentProcessor(BankTransferPaymentSettings bankTransferPaymentSettings,
        ILocalizationService localizationService,
        IOrderTotalCalculationService orderTotalCalculationService,
        ISettingService settingService,
        IWebHelper webHelper)
    {
        _bankTransferPaymentSettings = bankTransferPaymentSettings;
        _localizationService = localizationService;
        _orderTotalCalculationService = orderTotalCalculationService;
        _settingService = settingService;
        _webHelper = webHelper;
    }

    #endregion

    #region Methods

    /// <summary>
    /// Process a payment
    /// </summary>
    public Task<ProcessPaymentResult> ProcessPaymentAsync(ProcessPaymentRequest processPaymentRequest)
    {
        return Task.FromResult(new ProcessPaymentResult
        {
            NewPaymentStatus = PaymentStatus.Pending
        });
    }

    /// <summary>
    /// Post process payment (used by payment gateways that require redirecting to a third-party URL)
    /// </summary>
    public Task PostProcessPaymentAsync(PostProcessPaymentRequest postProcessPaymentRequest)
    {
        return Task.CompletedTask;
    }

    /// <summary>
    /// Returns a value indicating whether payment method should be hidden during checkout
    /// </summary>
    public Task<bool> HidePaymentMethodAsync(IList<ShoppingCartItem> cart)
    {
        return Task.FromResult(false);
    }

    /// <summary>
    /// Gets additional handling fee
    /// </summary>
    public async Task<decimal> GetAdditionalHandlingFeeAsync(IList<ShoppingCartItem> cart)
    {
        return await _orderTotalCalculationService.CalculatePaymentAdditionalFeeAsync(cart,
            _bankTransferPaymentSettings.AdditionalFee, _bankTransferPaymentSettings.AdditionalFeePercentage);
    }

    /// <summary>
    /// Captures payment
    /// </summary>
    public Task<CapturePaymentResult> CaptureAsync(CapturePaymentRequest capturePaymentRequest)
    {
        return Task.FromResult(new CapturePaymentResult { Errors = new[] { "Capture method not supported" } });
    }

    /// <summary>
    /// Refunds a payment
    /// </summary>
    public Task<RefundPaymentResult> RefundAsync(RefundPaymentRequest refundPaymentRequest)
    {
        return Task.FromResult(new RefundPaymentResult { Errors = new[] { "Refund method not supported" } });
    }

    /// <summary>
    /// Voids a payment
    /// </summary>
    public Task<VoidPaymentResult> VoidAsync(VoidPaymentRequest voidPaymentRequest)
    {
        return Task.FromResult(new VoidPaymentResult { Errors = new[] { "Void method not supported" } });
    }

    /// <summary>
    /// Process recurring payment
    /// </summary>
    public Task<ProcessPaymentResult> ProcessRecurringPaymentAsync(ProcessPaymentRequest processPaymentRequest)
    {
        return Task.FromResult(new ProcessPaymentResult { Errors = new[] { "Recurring payment not supported" } });
    }

    /// <summary>
    /// Cancels a recurring payment
    /// </summary>
    public Task<CancelRecurringPaymentResult> CancelRecurringPaymentAsync(CancelRecurringPaymentRequest cancelPaymentRequest)
    {
        return Task.FromResult(new CancelRecurringPaymentResult { Errors = new[] { "Recurring payment not supported" } });
    }

    /// <summary>
    /// Gets a value indicating whether customers can complete a payment after order is placed but not completed (for redirection payment methods)
    /// </summary>
    public Task<bool> CanRePostProcessPaymentAsync(Order order)
    {
        ArgumentNullException.ThrowIfNull(order);

        return Task.FromResult(false);
    }

    /// <summary>
    /// Validate payment form
    /// </summary>
    public Task<IList<string>> ValidatePaymentFormAsync(IFormCollection form)
    {
        return Task.FromResult<IList<string>>(new List<string>());
    }

    /// <summary>
    /// Get payment information
    /// </summary>
    public Task<ProcessPaymentRequest> GetPaymentInfoAsync(IFormCollection form)
    {
        return Task.FromResult(new ProcessPaymentRequest());
    }

    /// <summary>
    /// Gets a configuration page URL
    /// </summary>
    public override string GetConfigurationPageUrl()
    {
        return $"{_webHelper.GetStoreLocation()}Admin/PaymentBankTransfer/Configure";
    }

    /// <summary>
    /// Gets a type of a view component for displaying plugin in public store ("payment info" checkout step)
    /// </summary>
    public Type GetPublicViewComponent()
    {
        return typeof(BankTransferViewComponent);
    }

    /// <summary>
    /// Install the plugin
    /// </summary>
    public override async Task InstallAsync()
    {
        var settings = new BankTransferPaymentSettings
        {
            DescriptionText = "<p>Siparişinizi tamamladıktan sonra aşağıdaki banka hesabına havale/EFT yapınız.</p><p>Ödeme açıklamasına sipariş numaranızı yazmayı unutmayın.</p>"
        };
        await _settingService.SaveSettingAsync(settings);

        var turkishResources = new Dictionary<string, string>
        {
            ["Plugins.Payments.BankTransfer.AdditionalFee"] = "Ek ücret",
            ["Plugins.Payments.BankTransfer.AdditionalFee.Hint"] = "Ek ücret tutarı.",
            ["Plugins.Payments.BankTransfer.AdditionalFeePercentage"] = "Ek ücret. Yüzde kullan",
            ["Plugins.Payments.BankTransfer.AdditionalFeePercentage.Hint"] = "Sipariş toplamına yüzde olarak ek ücret uygulanıp uygulanmayacağını belirler. Etkin değilse sabit değer kullanılır.",
            ["Plugins.Payments.BankTransfer.DescriptionText"] = "Açıklama",
            ["Plugins.Payments.BankTransfer.DescriptionText.Hint"] = "Ödeme sırasında müşterilere gösterilecek bilgiyi girin",
            ["Plugins.Payments.BankTransfer.BankName"] = "Banka adı",
            ["Plugins.Payments.BankTransfer.BankName.Hint"] = "Banka adını girin.",
            ["Plugins.Payments.BankTransfer.AccountHolder"] = "Hesap sahibi",
            ["Plugins.Payments.BankTransfer.AccountHolder.Hint"] = "Hesap sahibi adını girin.",
            ["Plugins.Payments.BankTransfer.Iban"] = "IBAN",
            ["Plugins.Payments.BankTransfer.Iban.Hint"] = "IBAN numarasını girin.",
            ["Plugins.Payments.BankTransfer.BranchCode"] = "Şube kodu",
            ["Plugins.Payments.BankTransfer.BranchCode.Hint"] = "Şube kodunu girin.",
            ["Plugins.Payments.BankTransfer.PaymentMethodDescription"] = "Havale / EFT ile ödeme",
            ["Plugins.Payments.BankTransfer.Fields.Bank"] = "Banka",
            ["Plugins.Payments.BankTransfer.Fields.AccountHolder"] = "Hesap sahibi",
            ["Plugins.Payments.BankTransfer.Fields.Iban"] = "IBAN",
            ["Plugins.Payments.BankTransfer.Fields.Branch"] = "Şube"
        };

        var englishResources = new Dictionary<string, string>
        {
            ["Plugins.Payments.BankTransfer.AdditionalFee"] = "Additional fee",
            ["Plugins.Payments.BankTransfer.AdditionalFee.Hint"] = "The additional fee.",
            ["Plugins.Payments.BankTransfer.AdditionalFeePercentage"] = "Additional fee. Use percentage",
            ["Plugins.Payments.BankTransfer.AdditionalFeePercentage.Hint"] = "Determines whether to apply a percentage additional fee to the order total. If not enabled, a fixed value is used.",
            ["Plugins.Payments.BankTransfer.DescriptionText"] = "Description",
            ["Plugins.Payments.BankTransfer.DescriptionText.Hint"] = "Enter info that will be shown to customers during checkout",
            ["Plugins.Payments.BankTransfer.BankName"] = "Bank name",
            ["Plugins.Payments.BankTransfer.BankName.Hint"] = "Enter the bank name.",
            ["Plugins.Payments.BankTransfer.AccountHolder"] = "Account holder",
            ["Plugins.Payments.BankTransfer.AccountHolder.Hint"] = "Enter the account holder name.",
            ["Plugins.Payments.BankTransfer.Iban"] = "IBAN",
            ["Plugins.Payments.BankTransfer.Iban.Hint"] = "Enter the IBAN number.",
            ["Plugins.Payments.BankTransfer.BranchCode"] = "Branch code",
            ["Plugins.Payments.BankTransfer.BranchCode.Hint"] = "Enter the branch code.",
            ["Plugins.Payments.BankTransfer.PaymentMethodDescription"] = "Pay by bank transfer",
            ["Plugins.Payments.BankTransfer.Fields.Bank"] = "Bank",
            ["Plugins.Payments.BankTransfer.Fields.AccountHolder"] = "Account holder",
            ["Plugins.Payments.BankTransfer.Fields.Iban"] = "IBAN",
            ["Plugins.Payments.BankTransfer.Fields.Branch"] = "Branch"
        };

        foreach (var resource in turkishResources)
            await _localizationService.AddOrUpdateLocaleResourceAsync(resource.Key, resource.Value, "tr-TR");

        foreach (var resource in englishResources)
            await _localizationService.AddOrUpdateLocaleResourceAsync(resource.Key, resource.Value, "en-US");

        await base.InstallAsync();
    }

    /// <summary>
    /// Uninstall the plugin
    /// </summary>
    public override async Task UninstallAsync()
    {
        await _settingService.DeleteSettingAsync<BankTransferPaymentSettings>();

        await _localizationService.DeleteLocaleResourcesAsync("Plugins.Payments.BankTransfer");

        await base.UninstallAsync();
    }

    /// <summary>
    /// Gets a payment method description that will be displayed on checkout pages in the public store
    /// </summary>
    public async Task<string> GetPaymentMethodDescriptionAsync()
    {
        return await _localizationService.GetResourceAsync("Plugins.Payments.BankTransfer.PaymentMethodDescription");
    }

    #endregion

    #region Properties

    /// <summary>
    /// Gets a value indicating whether capture is supported
    /// </summary>
    public bool SupportCapture => false;

    /// <summary>
    /// Gets a value indicating whether partial refund is supported
    /// </summary>
    public bool SupportPartiallyRefund => false;

    /// <summary>
    /// Gets a value indicating whether refund is supported
    /// </summary>
    public bool SupportRefund => false;

    /// <summary>
    /// Gets a value indicating whether void is supported
    /// </summary>
    public bool SupportVoid => false;

    /// <summary>
    /// Gets a recurring payment type of payment method
    /// </summary>
    public RecurringPaymentType RecurringPaymentType => RecurringPaymentType.NotSupported;

    /// <summary>
    /// Gets a payment method type
    /// </summary>
    public PaymentMethodType PaymentMethodType => PaymentMethodType.Standard;

    /// <summary>
    /// Gets a value indicating whether we should display a payment information page for this plugin
    /// </summary>
    public bool SkipPaymentInfo => false;

    #endregion
}
