using Microsoft.AspNetCore.Mvc;
using Nop.Core;
using Nop.Core.Domain.Orders;
using Nop.Core.Domain.Payments;
using Nop.Services.Catalog;
using Nop.Services.Common;
using Nop.Services.Configuration;
using Nop.Services.Directory;
using Nop.Services.Localization;
using Nop.Services.Orders;
using Nop.Web.Framework.Components;
using Nop.Web.Framework.Infrastructure;

namespace Nop.Plugin.Payments.BankTransfer.Components;

public class BankTransferOrderInstructionsViewComponent(
    IOrderService orderService,
    ISettingService settingService,
    IWorkContext workContext,
    IAddressService addressService,
    ICurrencyService currencyService,
    IPriceFormatter priceFormatter,
    ILocalizationService localizationService) : NopViewComponent
{
    public async Task<IViewComponentResult> InvokeAsync(string widgetZone, object additionalData)
    {
        var orderIdValue = additionalData?.GetType().GetProperty("OrderId")?.GetValue(additionalData)
            ?? additionalData?.GetType().GetProperty("Id")?.GetValue(additionalData);
        if (!int.TryParse(orderIdValue?.ToString(), out var orderId) || orderId <= 0)
            return Content(string.Empty);

        var order = await orderService.GetOrderByIdAsync(orderId);
        var customer = await workContext.GetCurrentCustomerAsync();
        if (order == null || order.Deleted || order.CustomerId != customer.Id
            || !string.Equals(order.PaymentMethodSystemName,
                BankTransferPaymentProcessor.SystemName, StringComparison.OrdinalIgnoreCase))
            return Content(string.Empty);

        var settings = await settingService.LoadSettingAsync<BankTransferPaymentSettings>(order.StoreId);
        var bankInfo = BankTransferPaymentInfoModel.Create(settings);
        if (widgetZone != PublicWidgetZones.CheckoutCompletedTop)
            return View("~/Plugins/Payments.BankTransfer/Views/PaymentInfo.cshtml", bankInfo);

        var renderKey = $"BankTransfer.CompletedRendered.{order.Id}";
        if (HttpContext.Items.ContainsKey(renderKey))
            return Content(string.Empty);
        HttpContext.Items[renderKey] = true;

        var language = await workContext.GetWorkingLanguageAsync();
        var address = await addressService.GetAddressByIdAsync(order.BillingAddressId);
        var amount = currencyService.ConvertCurrency(order.OrderTotal, order.CurrencyRate);
        var model = new BankTransferCompletedModel
        {
            Accounts = bankInfo.Accounts,
            OrderId = order.Id,
            OrderNumber = order.CustomOrderNumber,
            FirstName = address?.FirstName ?? string.Empty,
            Total = await priceFormatter.FormatPriceAsync(amount, true, order.CustomerCurrencyCode, false, language.Id),
            PaymentStatus = await localizationService.GetLocalizedEnumAsync(order.PaymentStatus, language.Id),
            IsEnglish = language.LanguageCulture?.StartsWith("en", StringComparison.OrdinalIgnoreCase) == true,
            AwaitingPayment = order.PaymentStatus == PaymentStatus.Pending && order.OrderStatus != OrderStatus.Cancelled,
            Cancelled = order.OrderStatus == OrderStatus.Cancelled
        };
        return View("~/Plugins/Payments.BankTransfer/Views/CompletedOrder.cshtml", model);
    }
}

public class BankTransferCompletedModel : BankTransferPaymentInfoModel
{
    public int OrderId { get; set; }
    public string OrderNumber { get; set; }
    public string FirstName { get; set; }
    public string Total { get; set; }
    public string PaymentStatus { get; set; }
    public bool IsEnglish { get; set; }
    public bool AwaitingPayment { get; set; }
    public bool Cancelled { get; set; }
}
