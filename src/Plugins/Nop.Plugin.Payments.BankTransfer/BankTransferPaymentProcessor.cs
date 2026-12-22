using Microsoft.AspNetCore.Http;
using Nop.Core;
using Nop.Core.Domain.Customers;
using Nop.Core.Domain.Cms;
using Nop.Core.Domain.Discounts;
using Nop.Core.Domain.Orders;
using Nop.Core.Domain.Payments;
using Nop.Plugin.Payments.BankTransfer.Components;
using Nop.Services.Cms;
using Nop.Services.Configuration;
using Nop.Services.Common;
using Nop.Services.Discounts;
using Nop.Services.Helpers;
using Nop.Services.Localization;
using Nop.Services.Payments;
using Nop.Services.Plugins;
using Nop.Web.Framework.Infrastructure;

namespace Nop.Plugin.Payments.BankTransfer;

public class BankTransferPaymentProcessor : BasePlugin, IPaymentMethod, IDiscountRequirementRule, IWidgetPlugin
{
    public const string SystemName = "Payments.BankTransfer";
    public const string PaymentDiscountName = "Havale/EFT ödemesinde %5 indirim";

    private readonly IDiscountService _discountService;
    private readonly IGenericAttributeService _genericAttributeService;
    private readonly ILocalizationService _localizationService;
    private readonly IWebHelper _webHelper;
    private readonly ISettingService _settingService;
    private readonly WidgetSettings _widgetSettings;

    public BankTransferPaymentProcessor(
        IDiscountService discountService,
        IGenericAttributeService genericAttributeService,
        ILocalizationService localizationService,
        IWebHelper webHelper,
        ISettingService settingService,
        WidgetSettings widgetSettings)
    {
        _discountService = discountService;
        _genericAttributeService = genericAttributeService;
        _localizationService = localizationService;
        _webHelper = webHelper;
        _settingService = settingService;
        _widgetSettings = widgetSettings;
    }

    public Task<ProcessPaymentResult> ProcessPaymentAsync(ProcessPaymentRequest processPaymentRequest) =>
        Task.FromResult(new ProcessPaymentResult { NewPaymentStatus = PaymentStatus.Pending });

    public Task PostProcessPaymentAsync(PostProcessPaymentRequest postProcessPaymentRequest) => Task.CompletedTask;

    public async Task<bool> HidePaymentMethodAsync(IList<ShoppingCartItem> cart)
    {
        await EnsureWidgetActiveAsync();
        return false;
    }

    public Task<decimal> GetAdditionalHandlingFeeAsync(IList<ShoppingCartItem> cart) => Task.FromResult(decimal.Zero);

    public Task<CapturePaymentResult> CaptureAsync(CapturePaymentRequest capturePaymentRequest) =>
        Task.FromResult(new CapturePaymentResult { Errors = ["Capture method not supported"] });

    public Task<RefundPaymentResult> RefundAsync(RefundPaymentRequest refundPaymentRequest) =>
        Task.FromResult(new RefundPaymentResult { Errors = ["Refund method not supported"] });

    public Task<VoidPaymentResult> VoidAsync(VoidPaymentRequest voidPaymentRequest) =>
        Task.FromResult(new VoidPaymentResult { Errors = ["Void method not supported"] });

    public Task<ProcessPaymentResult> ProcessRecurringPaymentAsync(ProcessPaymentRequest processPaymentRequest) =>
        Task.FromResult(new ProcessPaymentResult { Errors = ["Recurring payment not supported"] });

    public Task<CancelRecurringPaymentResult> CancelRecurringPaymentAsync(CancelRecurringPaymentRequest cancelPaymentRequest) =>
        Task.FromResult(new CancelRecurringPaymentResult { Errors = ["Recurring payment not supported"] });

    public Task<bool> CanRePostProcessPaymentAsync(Order order) => Task.FromResult(false);

    public Task<IList<string>> ValidatePaymentFormAsync(IFormCollection form) =>
        Task.FromResult<IList<string>>([]);

    public Task<ProcessPaymentRequest> GetPaymentInfoAsync(IFormCollection form) =>
        Task.FromResult(new ProcessPaymentRequest());

    public Type GetPublicViewComponent() => typeof(BankTransferPaymentInfoViewComponent);

    public override string GetConfigurationPageUrl() =>
        $"{_webHelper.GetStoreLocation()}Admin/PaymentBankTransfer/Configure";

    public bool HideInWidgetList => true;

    public Task<IList<string>> GetWidgetZonesAsync() => Task.FromResult<IList<string>>(
    [
        PublicWidgetZones.CheckoutCompletedTop,
        PublicWidgetZones.OrderDetailsPageOverview
    ]);

    public Type GetWidgetViewComponent(string widgetZone) => typeof(BankTransferOrderInstructionsViewComponent);

    public async Task<string> GetPaymentMethodDescriptionAsync()
    {
        // This payment plugin also renders the bank instructions on the order-completed page.
        // Activate its widget automatically when the payment method is used.
        await EnsureWidgetActiveAsync();
        return "Havale/EFT yönteminde %5 indirim fırsatı.";
    }

    public Task<DiscountRequirementValidationResult> CheckRequirementAsync(DiscountRequirementValidationRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (request.Customer == null)
            return Task.FromResult(new DiscountRequirementValidationResult());

        return CheckSelectedPaymentMethodAsync(request);
    }

    private async Task<DiscountRequirementValidationResult> CheckSelectedPaymentMethodAsync(DiscountRequirementValidationRequest request)
    {
        var selectedPaymentMethod = await _genericAttributeService.GetAttributeAsync<string>(
            request.Customer,
            NopCustomerDefaults.SelectedPaymentMethodAttribute,
            request.Store?.Id ?? 0);

        return new DiscountRequirementValidationResult
        {
            IsValid = string.Equals(selectedPaymentMethod, SystemName, StringComparison.OrdinalIgnoreCase)
        };
    }

    public string GetConfigurationUrl(int discountId, int? discountRequirementId) => string.Empty;

    public override async Task InstallAsync()
    {
        await _localizationService.AddOrUpdateLocaleResourceAsync(new Dictionary<string, string>
        {
            ["Plugins.Payments.BankTransfer.PaymentMethodDescription"] = "Havale / EFT ile ödeme yapın ve sipariş ara toplamında %5 indirim kazanın.",
            ["Plugins.Payments.BankTransfer.PaymentInfo.Title"] = "Banka havalesi / EFT bilgileri",
            ["Plugins.Payments.BankTransfer.PaymentInfo.Instructions"] = "Siparişinizi tamamladıktan sonra aşağıdaki hesaplardan birine havale/EFT yapın. Açıklama alanına sipariş numaranızı yazın.",
            ["Plugins.Payments.BankTransfer.PaymentInfo.Bank"] = "Banka",
            ["Plugins.Payments.BankTransfer.PaymentInfo.AccountHolder"] = "Hesap sahibi",
            ["Plugins.Payments.BankTransfer.PaymentInfo.Iban"] = "IBAN",
            ["Plugins.Payments.BankTransfer.PaymentInfo.Discount"] = "Bu ödeme yöntemiyle ürün ara toplamında %5 indirim uygulanır."
        });

        await EnsurePaymentDiscountAsync();
        await EnsureWidgetActiveAsync();
        await base.InstallAsync();
    }

    public override async Task UpdateAsync(string currentVersion, string targetVersion)
    {
        // Repair discounts created by earlier versions when the plugin is upgraded.
        await EnsurePaymentDiscountAsync();
        await base.UpdateAsync(currentVersion, targetVersion);
    }

    public override async Task UninstallAsync()
    {
        var discounts = await _discountService.GetAllDiscountsAsync(
            DiscountType.AssignedToOrderSubTotal,
            discountName: PaymentDiscountName,
            showHidden: true,
            isActive: null);

        foreach (var discount in discounts)
            await _discountService.DeleteDiscountAsync(discount);

        if (_widgetSettings.ActiveWidgetSystemNames.RemoveAll(name =>
                string.Equals(name, SystemName, StringComparison.OrdinalIgnoreCase)) > 0)
            await _settingService.SaveSettingAsync(_widgetSettings);

        await _localizationService.DeleteLocaleResourcesAsync("Plugins.Payments.BankTransfer");
        await base.UninstallAsync();
    }

    private async Task EnsureWidgetActiveAsync()
    {
        if (_widgetSettings.ActiveWidgetSystemNames.Any(name =>
                string.Equals(name, SystemName, StringComparison.OrdinalIgnoreCase)))
            return;

        _widgetSettings.ActiveWidgetSystemNames.Add(SystemName);
        await _settingService.SaveSettingAsync(_widgetSettings);
    }

    private async Task EnsurePaymentDiscountAsync()
    {
        var discounts = await _discountService.GetAllDiscountsAsync(
            DiscountType.AssignedToOrderSubTotal,
            discountName: PaymentDiscountName,
            showHidden: true,
            isActive: null);

        var discount = discounts.FirstOrDefault();
        if (discount == null)
        {
            discount = new Discount { Name = PaymentDiscountName };
            await _discountService.InsertDiscountAsync(discount);
        }

        discount.Name = PaymentDiscountName;
        discount.AdminComment = "Otomatik havale/EFT ödeme yöntemi indirimi. Bu eklenti tarafından yönetilir.";
        discount.DiscountType = DiscountType.AssignedToOrderSubTotal;
        discount.UsePercentage = true;
        discount.DiscountPercentage = 5m;
        discount.DiscountAmount = decimal.Zero;
        discount.RequiresCouponCode = false;
        discount.CouponCode = string.Empty;
        discount.IsCumulative = false;
        discount.DiscountLimitation = DiscountLimitationType.Unlimited;
        discount.IsActive = true;
        await _discountService.UpdateDiscountAsync(discount);

        var requirements = await _discountService.GetAllDiscountRequirementsAsync(discount.Id);
        var group = requirements.FirstOrDefault(requirement => requirement.IsGroup && !requirement.ParentId.HasValue);
        if (group == null)
        {
            group = new DiscountRequirement
            {
                DiscountId = discount.Id,
                IsGroup = true,
                InteractionType = RequirementGroupInteractionType.And,
                DiscountRequirementRuleSystemName = "Havale/EFT ödeme koşulları"
            };
            await _discountService.InsertDiscountRequirementAsync(group);
        }
        else if (group.InteractionType != RequirementGroupInteractionType.And)
        {
            group.InteractionType = RequirementGroupInteractionType.And;
            await _discountService.UpdateDiscountRequirementAsync(group);
        }

        // Without a top-level group, NopCommerce treats the discount as unconditional.
        var paymentRequirement = requirements.FirstOrDefault(requirement =>
            requirement.DiscountRequirementRuleSystemName == SystemName && !requirement.IsGroup);
        if (paymentRequirement == null)
        {
            await _discountService.InsertDiscountRequirementAsync(new DiscountRequirement
            {
                DiscountId = discount.Id,
                ParentId = group.Id,
                DiscountRequirementRuleSystemName = SystemName
            });
        }
        else if (paymentRequirement.ParentId != group.Id || paymentRequirement.InteractionType.HasValue)
        {
            paymentRequirement.ParentId = group.Id;
            paymentRequirement.InteractionType = null;
            await _discountService.UpdateDiscountRequirementAsync(paymentRequirement);
        }
    }

    public bool SupportCapture => false;
    public bool SupportPartiallyRefund => false;
    public bool SupportRefund => false;
    public bool SupportVoid => false;
    public RecurringPaymentType RecurringPaymentType => RecurringPaymentType.NotSupported;
    public PaymentMethodType PaymentMethodType => PaymentMethodType.Standard;
    public bool SkipPaymentInfo => true;
}
