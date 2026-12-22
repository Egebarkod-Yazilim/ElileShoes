using Nop.Services.Helpers;
using Microsoft.AspNetCore.Http;
using Nop.Core;
using Nop.Core.Domain.Orders;
using Nop.Core.Domain.Payments;
using Nop.Plugin.Payments.PayTr.Components;
using Nop.Plugin.Payments.PayTr.Services;
using Nop.Services.Configuration;
using Nop.Services.Localization;
using Nop.Services.Orders;
using Nop.Services.Payments;
using Nop.Services.Plugins;

namespace Nop.Plugin.Payments.PayTr;

/// <summary>
/// PayTR payment processor
/// </summary>
public class PayTrPaymentProcessor : BasePlugin, IPaymentMethod
{
    #region Fields

    protected readonly IHttpContextAccessor _httpContextAccessor;
    protected readonly ILocalizationService _localizationService;
    protected readonly IOrderTotalCalculationService _orderTotalCalculationService;
    protected readonly PayTrService _payTrService;
    protected readonly ISettingService _settingService;
    protected readonly IWebHelper _webHelper;
    protected readonly PayTrPaymentSettings _payTrPaymentSettings;

    #endregion

    #region Ctor

    public PayTrPaymentProcessor(IHttpContextAccessor httpContextAccessor,
        ILocalizationService localizationService,
        IOrderTotalCalculationService orderTotalCalculationService,
        PayTrService payTrService,
        ISettingService settingService,
        IWebHelper webHelper,
        PayTrPaymentSettings payTrPaymentSettings)
    {
        _httpContextAccessor = httpContextAccessor;
        _localizationService = localizationService;
        _orderTotalCalculationService = orderTotalCalculationService;
        _payTrService = payTrService;
        _settingService = settingService;
        _webHelper = webHelper;
        _payTrPaymentSettings = payTrPaymentSettings;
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
        ArgumentNullException.ThrowIfNull(postProcessPaymentRequest.Order);

        var redirectUrl = $"{_webHelper.GetStoreLocation()}PaymentPayTr/Pay/{postProcessPaymentRequest.Order.OrderGuid}";
        _httpContextAccessor.HttpContext?.Response.Redirect(redirectUrl);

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
            _payTrPaymentSettings.AdditionalFee, _payTrPaymentSettings.AdditionalFeePercentage);
    }

    /// <summary>
    /// Captures payment
    /// </summary>
    public Task<CapturePaymentResult> CaptureAsync(CapturePaymentRequest capturePaymentRequest)
    {
        var result = new CapturePaymentResult();
        result.AddError("Capture method not supported");
        return Task.FromResult(result);
    }

    /// <summary>
    /// Refunds a payment
    /// </summary>
    public Task<RefundPaymentResult> RefundAsync(RefundPaymentRequest refundPaymentRequest)
    {
        ArgumentNullException.ThrowIfNull(refundPaymentRequest);
        ArgumentNullException.ThrowIfNull(refundPaymentRequest.Order);

        return _payTrService.RefundAsync(
            refundPaymentRequest.Order,
            refundPaymentRequest.AmountToRefund,
            refundPaymentRequest.IsPartialRefund);
    }

    /// <summary>
    /// Voids a payment
    /// </summary>
    public Task<VoidPaymentResult> VoidAsync(VoidPaymentRequest voidPaymentRequest)
    {
        var result = new VoidPaymentResult();
        result.AddError("Void method not supported");
        return Task.FromResult(result);
    }

    /// <summary>
    /// Process recurring payment
    /// </summary>
    public Task<ProcessPaymentResult> ProcessRecurringPaymentAsync(ProcessPaymentRequest processPaymentRequest)
    {
        var result = new ProcessPaymentResult();
        result.AddError("Recurring payment not supported");
        return Task.FromResult(result);
    }

    /// <summary>
    /// Cancels a recurring payment
    /// </summary>
    public Task<CancelRecurringPaymentResult> CancelRecurringPaymentAsync(CancelRecurringPaymentRequest cancelPaymentRequest)
    {
        var result = new CancelRecurringPaymentResult();
        result.AddError("Recurring payment not supported");
        return Task.FromResult(result);
    }

    /// <summary>
    /// Gets a value indicating whether customers can complete a payment after order is placed but not completed
    /// </summary>
    public Task<bool> CanRePostProcessPaymentAsync(Order order)
    {
        ArgumentNullException.ThrowIfNull(order);

        return Task.FromResult(order.PaymentStatus == PaymentStatus.Pending);
    }

    /// <summary>
    /// Validate payment form
    /// </summary>
    public Task<IList<string>> ValidatePaymentFormAsync(IFormCollection form)
    {
        return Task.FromResult<IList<string>>([]);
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
        return $"{_webHelper.GetStoreLocation()}Admin/PaymentPayTr/Configure";
    }

    /// <summary>
    /// Gets a type of a view component for displaying plugin in public store ("payment info" checkout step)
    /// </summary>
    public Type GetPublicViewComponent()
    {
        return typeof(PaymentPayTrViewComponent);
    }

    /// <summary>
    /// Install the plugin
    /// </summary>
    public override async Task InstallAsync()
    {
        var settings = new PayTrPaymentSettings
        {
            Currency = "TL",
            Language = "tr",
            TimeoutLimit = 30,
            DebugOn = true
        };
        await _settingService.SaveSettingAsync(settings);

        var englishResources = new Dictionary<string, string>
        {
            ["Plugins.Payments.PayTr.Fields.MerchantId"] = "Merchant ID",
            ["Plugins.Payments.PayTr.Fields.MerchantId.Hint"] = "Enter your PayTR merchant ID.",
            ["Plugins.Payments.PayTr.Fields.MerchantKey"] = "Merchant key",
            ["Plugins.Payments.PayTr.Fields.MerchantKey.Hint"] = "Enter your PayTR merchant key.",
            ["Plugins.Payments.PayTr.Fields.MerchantSalt"] = "Merchant salt",
            ["Plugins.Payments.PayTr.Fields.MerchantSalt.Hint"] = "Enter your PayTR merchant salt.",
            ["Plugins.Payments.PayTr.Fields.TestMode"] = "Test mode",
            ["Plugins.Payments.PayTr.Fields.TestMode.Hint"] = "Enable PayTR test mode.",
            ["Plugins.Payments.PayTr.Fields.DebugOn"] = "Debug mode",
            ["Plugins.Payments.PayTr.Fields.DebugOn.Hint"] = "Show PayTR error messages during integration.",
            ["Plugins.Payments.PayTr.Fields.NoInstallment"] = "No installment",
            ["Plugins.Payments.PayTr.Fields.NoInstallment.Hint"] = "Set to 1 to disable installment options.",
            ["Plugins.Payments.PayTr.Fields.MaxInstallment"] = "Maximum installment",
            ["Plugins.Payments.PayTr.Fields.MaxInstallment.Hint"] = "Maximum installment count. Use 0 for PayTR default.",
            ["Plugins.Payments.PayTr.Fields.Currency"] = "Currency",
            ["Plugins.Payments.PayTr.Fields.Currency.Hint"] = "Payment currency code (for example TL).",
            ["Plugins.Payments.PayTr.Fields.Language"] = "Language",
            ["Plugins.Payments.PayTr.Fields.Language.Hint"] = "PayTR iframe language (for example tr).",
            ["Plugins.Payments.PayTr.Fields.TimeoutLimit"] = "Timeout limit",
            ["Plugins.Payments.PayTr.Fields.TimeoutLimit.Hint"] = "Payment timeout in minutes.",
            ["Plugins.Payments.PayTr.Fields.AdditionalFee"] = "Additional fee",
            ["Plugins.Payments.PayTr.Fields.AdditionalFee.Hint"] = "Enter additional fee to charge your customers.",
            ["Plugins.Payments.PayTr.Fields.AdditionalFeePercentage"] = "Additional fee. Use percentage",
            ["Plugins.Payments.PayTr.Fields.AdditionalFeePercentage.Hint"] = "Determines whether to apply a percentage additional fee to the order total. If not enabled, a fixed value is used.",
            ["Plugins.Payments.PayTr.PaymentMethodDescription"] = "Secure payment with PayTR",
            ["Plugins.Payments.PayTr.PaymentInfo.Message"] = "You will be redirected to PayTR to complete your payment.",
            ["Plugins.Payments.PayTr.PaymentFailed"] = "Payment failed. Please try again.",
            ["Plugins.Payments.PayTr.PaymentSuccess"] = "Payment completed successfully."
        };

        var turkishResources = new Dictionary<string, string>
        {
            ["Plugins.Payments.PayTr.Fields.MerchantId"] = "Mağaza No",
            ["Plugins.Payments.PayTr.Fields.MerchantId.Hint"] = "PayTR mağaza numaranızı girin.",
            ["Plugins.Payments.PayTr.Fields.MerchantKey"] = "Mağaza Parolası",
            ["Plugins.Payments.PayTr.Fields.MerchantKey.Hint"] = "PayTR mağaza parolanızı girin.",
            ["Plugins.Payments.PayTr.Fields.MerchantSalt"] = "Mağaza Gizli Anahtarı",
            ["Plugins.Payments.PayTr.Fields.MerchantSalt.Hint"] = "PayTR mağaza gizli anahtarınızı girin.",
            ["Plugins.Payments.PayTr.Fields.TestMode"] = "Test modu",
            ["Plugins.Payments.PayTr.Fields.TestMode.Hint"] = "PayTR test modunu etkinleştirin.",
            ["Plugins.Payments.PayTr.Fields.DebugOn"] = "Hata ayıklama",
            ["Plugins.Payments.PayTr.Fields.DebugOn.Hint"] = "Entegrasyon sırasında PayTR hata mesajlarını gösterir.",
            ["Plugins.Payments.PayTr.Fields.NoInstallment"] = "Taksit yok",
            ["Plugins.Payments.PayTr.Fields.NoInstallment.Hint"] = "Taksiti kapatmak için 1 girin.",
            ["Plugins.Payments.PayTr.Fields.MaxInstallment"] = "Maksimum taksit",
            ["Plugins.Payments.PayTr.Fields.MaxInstallment.Hint"] = "Maksimum taksit sayısı. PayTR varsayılanı için 0 kullanın.",
            ["Plugins.Payments.PayTr.Fields.Currency"] = "Para birimi",
            ["Plugins.Payments.PayTr.Fields.Currency.Hint"] = "Ödeme para birimi kodu (örneğin TL).",
            ["Plugins.Payments.PayTr.Fields.Language"] = "Dil",
            ["Plugins.Payments.PayTr.Fields.Language.Hint"] = "PayTR iframe dili (örneğin tr).",
            ["Plugins.Payments.PayTr.Fields.TimeoutLimit"] = "Zaman aşımı",
            ["Plugins.Payments.PayTr.Fields.TimeoutLimit.Hint"] = "Ödeme zaman aşımı süresi (dakika).",
            ["Plugins.Payments.PayTr.Fields.AdditionalFee"] = "Ek ücret",
            ["Plugins.Payments.PayTr.Fields.AdditionalFee.Hint"] = "Müşterilerinizden alınacak ek ücreti girin.",
            ["Plugins.Payments.PayTr.Fields.AdditionalFeePercentage"] = "Ek ücret yüzde olarak",
            ["Plugins.Payments.PayTr.Fields.AdditionalFeePercentage.Hint"] = "Ek ücretin yüzde olarak uygulanıp uygulanmayacağını belirler.",
            ["Plugins.Payments.PayTr.PaymentMethodDescription"] = "PayTR ile güvenli ödeme",
            ["Plugins.Payments.PayTr.PaymentInfo.Message"] = "Ödemenizi tamamlamak için PayTR sayfasına yönlendirileceksiniz.",
            ["Plugins.Payments.PayTr.PaymentFailed"] = "Ödeme başarısız oldu. Lütfen tekrar deneyin.",
            ["Plugins.Payments.PayTr.PaymentSuccess"] = "Ödeme başarıyla tamamlandı."
        };

        foreach (var resource in englishResources)
            await _localizationService.AddOrUpdateLocaleResourceAsync(resource.Key, resource.Value, "en-US");

        foreach (var resource in turkishResources)
            await _localizationService.AddOrUpdateLocaleResourceAsync(resource.Key, resource.Value, "tr-TR");

        await base.InstallAsync();
    }

    /// <summary>
    /// Uninstall the plugin
    /// </summary>
    public override async Task UninstallAsync()
    {
        await _settingService.DeleteSettingAsync<PayTrPaymentSettings>();
        await _localizationService.DeleteLocaleResourcesAsync("Plugins.Payments.PayTr");
        await base.UninstallAsync();
    }

    /// <summary>
    /// Gets a payment method description that will be displayed on checkout pages in the public store
    /// </summary>
    public async Task<string> GetPaymentMethodDescriptionAsync()
    {
        return await _localizationService.GetResourceAsync("Plugins.Payments.PayTr.PaymentMethodDescription");
    }

    #endregion

    #region Properties

    public bool SupportCapture => false;

    public bool SupportPartiallyRefund => true;

    public bool SupportRefund => true;

    public bool SupportVoid => false;

    public RecurringPaymentType RecurringPaymentType => RecurringPaymentType.NotSupported;

    public PaymentMethodType PaymentMethodType => PaymentMethodType.Redirection;

    public bool SkipPaymentInfo => true;

    #endregion
}
