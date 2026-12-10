using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Nop.Core;
using Nop.Core.Caching;
using Nop.Core.Domain.Orders;
using Nop.Data;
using Nop.Core.Domain.Payments;
using Nop.Core.Http;
using Nop.Plugin.Payments.PayTr.Models;
using Nop.Plugin.Payments.PayTr.Services;
using Nop.Services.Configuration;
using Nop.Services.Localization;
using Nop.Services.Logging;
using Nop.Services.Messages;
using Nop.Services.Orders;
using Nop.Services.Security;
using Nop.Web.Framework;
using Nop.Web.Framework.Controllers;
using Nop.Web.Framework.Mvc.Filters;
using NopLogger = Nop.Services.Logging.ILogger;

namespace Nop.Plugin.Payments.PayTr.Controllers;

public class PaymentPayTrController : BasePaymentController
{
    #region Fields

    private readonly ILocker _locker;
    private readonly IRepository<Order> _orders;
    protected readonly ILocalizationService _localizationService;
    protected readonly ILogger<PaymentPayTrController> _logger;
    private readonly NopLogger _nopLogger;
    protected readonly INotificationService _notificationService;
    protected readonly IOrderProcessingService _orderProcessingService;
    protected readonly IOrderService _orderService;
    protected readonly IPermissionService _permissionService;
    protected readonly PayTrService _payTrService;
    protected readonly ISettingService _settingService;
    protected readonly IStoreContext _storeContext;
    protected readonly IWorkContext _workContext;

    #endregion

    #region Ctor

    public PaymentPayTrController(ILocker locker, IRepository<Order> orders, ILocalizationService localizationService,
        ILogger<PaymentPayTrController> logger,
        NopLogger nopLogger,
        INotificationService notificationService,
        IOrderProcessingService orderProcessingService,
        IOrderService orderService,
        IPermissionService permissionService,
        PayTrService payTrService,
        ISettingService settingService,
        IStoreContext storeContext,
        IWorkContext workContext)
    {
        _locker = locker;
        _orders = orders;
        _localizationService = localizationService;
        _logger = logger;
        _nopLogger = nopLogger;
        _notificationService = notificationService;
        _orderProcessingService = orderProcessingService;
        _orderService = orderService;
        _permissionService = permissionService;
        _payTrService = payTrService;
        _settingService = settingService;
        _storeContext = storeContext;
        _workContext = workContext;
    }

    #endregion

    #region Utilities

    protected async Task<bool> CanAccessOrderAsync(Core.Domain.Orders.Order order)
    {
        var customer = await _workContext.GetCurrentCustomerAsync();
        return customer != null && order.CustomerId == customer.Id;
    }

    private Task<bool> WithPaymentLockAsync(int orderId, Func<Task> action)
        => _locker.PerformActionWithLockAsync($"PayTR.Order.{orderId}", TimeSpan.FromMinutes(5), action);

    private Task<bool> RecordPaymentAsync(int orderId, string merchantOid)
        => WithPaymentLockAsync(orderId, async () =>
        {
            var order = await _orders.GetByIdAsync(orderId);
            if (!string.Equals(order?.PaymentMethodSystemName, PayTrPaymentDefaults.SystemName, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("PayTR payment method mismatch.");

            if (!string.IsNullOrEmpty(order.CaptureTransactionId) && order.CaptureTransactionId != merchantOid)
                throw new InvalidOperationException($"Conflicting PayTR receipts for order {orderId}: {order.CaptureTransactionId}, {merchantOid}.");

            if (order.PaymentStatus is PaymentStatus.Paid or PaymentStatus.Refunded or PaymentStatus.PartiallyRefunded)
            {
                if (string.IsNullOrEmpty(order.CaptureTransactionId))
                {
                    order.CaptureTransactionId = merchantOid;
                    await _orderService.UpdateOrderAsync(order);
                }
                return;
            }

            order.CaptureTransactionId = merchantOid;
            if (order.OrderStatus == OrderStatus.Cancelled && order.PaymentStatus is PaymentStatus.Pending or PaymentStatus.Authorized)
            {
                // Preserve cancellation and stock changes. Record the charge so it can be refunded.
                order.PaymentStatus = PaymentStatus.Paid;
                order.PaidDateUtc = DateTime.UtcNow;
                await _orderService.UpdateOrderAsync(order);
                _logger.LogWarning("Payment received for cancelled PayTR order {OrderId}", orderId);
                return;
            }

            await _orderProcessingService.MarkOrderAsPaidAsync(order);
        });

    #endregion

    #region Methods

    [AuthorizeAdmin]
    [Area(AreaNames.ADMIN)]
    [AutoValidateAntiforgeryToken]
    [CheckPermission(StandardPermission.Configuration.MANAGE_PAYMENT_METHODS)]
    public async Task<IActionResult> Configure()
    {
        var storeScope = await _storeContext.GetActiveStoreScopeConfigurationAsync();
        var settings = await _settingService.LoadSettingAsync<PayTrPaymentSettings>(storeScope);

        var model = new ConfigurationModel
        {
            MerchantId = settings.MerchantId,
            MerchantKey = settings.MerchantKey,
            MerchantSalt = settings.MerchantSalt,
            TestMode = settings.TestMode,
            DebugOn = settings.DebugOn,
            NoInstallment = settings.NoInstallment,
            MaxInstallment = settings.MaxInstallment,
            Currency = settings.Currency,
            Language = settings.Language,
            TimeoutLimit = settings.TimeoutLimit,
            AdditionalFee = settings.AdditionalFee,
            AdditionalFeePercentage = settings.AdditionalFeePercentage,
            ActiveStoreScopeConfiguration = storeScope
        };

        if (storeScope > 0)
        {
            model.MerchantId_OverrideForStore = await _settingService.SettingExistsAsync(settings, x => x.MerchantId, storeScope);
            model.MerchantKey_OverrideForStore = await _settingService.SettingExistsAsync(settings, x => x.MerchantKey, storeScope);
            model.MerchantSalt_OverrideForStore = await _settingService.SettingExistsAsync(settings, x => x.MerchantSalt, storeScope);
            model.TestMode_OverrideForStore = await _settingService.SettingExistsAsync(settings, x => x.TestMode, storeScope);
            model.DebugOn_OverrideForStore = await _settingService.SettingExistsAsync(settings, x => x.DebugOn, storeScope);
            model.NoInstallment_OverrideForStore = await _settingService.SettingExistsAsync(settings, x => x.NoInstallment, storeScope);
            model.MaxInstallment_OverrideForStore = await _settingService.SettingExistsAsync(settings, x => x.MaxInstallment, storeScope);
            model.Currency_OverrideForStore = await _settingService.SettingExistsAsync(settings, x => x.Currency, storeScope);
            model.Language_OverrideForStore = await _settingService.SettingExistsAsync(settings, x => x.Language, storeScope);
            model.TimeoutLimit_OverrideForStore = await _settingService.SettingExistsAsync(settings, x => x.TimeoutLimit, storeScope);
            model.AdditionalFee_OverrideForStore = await _settingService.SettingExistsAsync(settings, x => x.AdditionalFee, storeScope);
            model.AdditionalFeePercentage_OverrideForStore = await _settingService.SettingExistsAsync(settings, x => x.AdditionalFeePercentage, storeScope);
        }

        return View("~/Plugins/Payments.PayTr/Views/Configure.cshtml", model);
    }

    [HttpPost]
    [AuthorizeAdmin]
    [Area(AreaNames.ADMIN)]
    [AutoValidateAntiforgeryToken]
    [CheckPermission(StandardPermission.Configuration.MANAGE_PAYMENT_METHODS)]
    public async Task<IActionResult> Configure(ConfigurationModel model)
    {
        if (!ModelState.IsValid)
            return await Configure();

        var storeScope = await _storeContext.GetActiveStoreScopeConfigurationAsync();
        var settings = await _settingService.LoadSettingAsync<PayTrPaymentSettings>(storeScope);

        settings.MerchantId = model.MerchantId;
        settings.MerchantKey = model.MerchantKey;
        settings.MerchantSalt = model.MerchantSalt;
        settings.TestMode = model.TestMode;
        settings.DebugOn = model.DebugOn;
        settings.NoInstallment = model.NoInstallment;
        settings.MaxInstallment = model.MaxInstallment;
        settings.Currency = model.Currency;
        settings.Language = model.Language;
        settings.TimeoutLimit = model.TimeoutLimit;
        settings.AdditionalFee = model.AdditionalFee;
        settings.AdditionalFeePercentage = model.AdditionalFeePercentage;

        await _settingService.SaveSettingOverridablePerStoreAsync(settings, x => x.MerchantId, model.MerchantId_OverrideForStore, storeScope, false);
        await _settingService.SaveSettingOverridablePerStoreAsync(settings, x => x.MerchantKey, model.MerchantKey_OverrideForStore, storeScope, false);
        await _settingService.SaveSettingOverridablePerStoreAsync(settings, x => x.MerchantSalt, model.MerchantSalt_OverrideForStore, storeScope, false);
        await _settingService.SaveSettingOverridablePerStoreAsync(settings, x => x.TestMode, model.TestMode_OverrideForStore, storeScope, false);
        await _settingService.SaveSettingOverridablePerStoreAsync(settings, x => x.DebugOn, model.DebugOn_OverrideForStore, storeScope, false);
        await _settingService.SaveSettingOverridablePerStoreAsync(settings, x => x.NoInstallment, model.NoInstallment_OverrideForStore, storeScope, false);
        await _settingService.SaveSettingOverridablePerStoreAsync(settings, x => x.MaxInstallment, model.MaxInstallment_OverrideForStore, storeScope, false);
        await _settingService.SaveSettingOverridablePerStoreAsync(settings, x => x.Currency, model.Currency_OverrideForStore, storeScope, false);
        await _settingService.SaveSettingOverridablePerStoreAsync(settings, x => x.Language, model.Language_OverrideForStore, storeScope, false);
        await _settingService.SaveSettingOverridablePerStoreAsync(settings, x => x.TimeoutLimit, model.TimeoutLimit_OverrideForStore, storeScope, false);
        await _settingService.SaveSettingOverridablePerStoreAsync(settings, x => x.AdditionalFee, model.AdditionalFee_OverrideForStore, storeScope, false);
        await _settingService.SaveSettingOverridablePerStoreAsync(settings, x => x.AdditionalFeePercentage, model.AdditionalFeePercentage_OverrideForStore, storeScope, false);

        await _settingService.ClearCacheAsync();

        _notificationService.SuccessNotification(await _localizationService.GetResourceAsync("Admin.Plugins.Saved"));

        return await Configure();
    }

    public async Task<IActionResult> Pay(Guid orderGuid)
    {
        var order = await _orderService.GetOrderByGuidAsync(orderGuid);
        if (order == null)
            return RedirectToRoute(NopRouteNames.General.HOMEPAGE);

        if (!await CanAccessOrderAsync(order))
            return Challenge();

        if (!order.PaymentMethodSystemName.Equals(PayTrPaymentDefaults.SystemName, StringComparison.InvariantCultureIgnoreCase))
            return RedirectToRoute(NopRouteNames.General.HOMEPAGE);

        if (order.PaymentStatus != PaymentStatus.Pending)
            return RedirectToRoute(NopRouteNames.Standard.CHECKOUT_COMPLETED, new { orderId = order.Id });

        var tokenResult = new PayTrCreateTokenResult { ErrorMessage = "Ödeme işlemi sürüyor. Lütfen sipariş durumunu kontrol edin." };
        await WithPaymentLockAsync(order.Id, async () =>
        {
            var current = await _orders.GetByIdAsync(order.Id);
            if (current?.PaymentStatus == PaymentStatus.Pending && current.OrderStatus != OrderStatus.Cancelled)
                tokenResult = await _payTrService.CreateTokenAsync(current);
        });
        var model = new PaymentInfoModel
        {
            Token = tokenResult.Token,
            ErrorMessage = tokenResult.Success ? string.Empty : tokenResult.ErrorMessage
        };

        return View("~/Plugins/Payments.PayTr/Views/PaymentInfo.cshtml", model);
    }

    [HttpPost]
    [AllowAnonymous]
    [IgnoreAntiforgeryToken]
    public async Task<IActionResult> Callback()
    {
        await _nopLogger.InformationAsync($"PayTR callback endpoint reached. Method: {Request.Method}; Path: {Request.Path}; ContentType: {Request.ContentType}; Host: {Request.Host}");
        try
        {
            var merchantOid = Request.Form["merchant_oid"].FirstOrDefault();
            var status = Request.Form["status"].FirstOrDefault();
            var totalAmount = Request.Form["total_amount"].FirstOrDefault();
            var hash = Request.Form["hash"].FirstOrDefault();

            if (string.IsNullOrEmpty(merchantOid) ||
                string.IsNullOrEmpty(status) ||
                string.IsNullOrEmpty(totalAmount) ||
                string.IsNullOrEmpty(hash))
                return await CallbackFailure("required callback fields are missing");

            var orderId = _payTrService.GetOrderIdFromMerchantOid(merchantOid);
            if (!orderId.HasValue)
                return await CallbackFailure("merchant order id is invalid");

            var order = await _orderService.GetOrderByIdAsync(orderId.Value);
            if (order == null)
                return await CallbackFailure("order was not found");

            // These fields help diagnose a rejected notification without exposing its signature.
            _logger.LogInformation(
                "PayTR callback received. OID: {MerchantOid}; OrderId: {OrderId}; Status: {Status}; TotalAmount: {TotalAmount}; StoreId: {StoreId}; Host: {Host}; Path: {Path}",
                merchantOid, order.Id, status, totalAmount, order.StoreId, Request.Host, Request.Path);

            if (!await _payTrService.ValidateCallbackHashAsync(merchantOid, status, totalAmount, hash, order.StoreId))
                return await CallbackFailure("callback signature validation failed");

            if (status == "success")
            {
                if (!await RecordPaymentAsync(order.Id, merchantOid))
                    return StatusCode(StatusCodes.Status503ServiceUnavailable);
            }
            else if (status != "failed")
                return await CallbackFailure("unknown callback status");

            // A failed attempt can be followed by a successful payment for the same order.

            return CallbackAcknowledgement();
        }
        catch (Exception exception)
        {
            // Keep callback diagnostics in server logs. Never log the posted form: it contains the signature.
            _logger.LogError(exception, "PayTR callback failed before it could be acknowledged. Path: {Path}; ContentType: {ContentType}",
                Request.Path, Request.ContentType);
            await _nopLogger.ErrorAsync($"PayTR callback processing exception. Path: {Request.Path}; ContentType: {Request.ContentType}", exception);
            return StatusCode(StatusCodes.Status500InternalServerError, "PayTR callback could not be processed");
        }
    }

    protected virtual IActionResult CallbackAcknowledgement()
    {
        return Content("OK", "text/plain; charset=utf-8");
    }

    protected virtual async Task<IActionResult> CallbackFailure(string reason)
    {
        _logger.LogWarning("PayTR callback was rejected: {Reason}. Path: {Path}; ContentType: {ContentType}",
            reason, Request.Path, Request.ContentType);
        await _nopLogger.WarningAsync($"PayTR callback was rejected: {reason}. Path: {Request.Path}; ContentType: {Request.ContentType}");
        return StatusCode(StatusCodes.Status400BadRequest, "PayTR notification failed");
    }

    public async Task<IActionResult> Success(int orderId)
    {
        var order = await _orderService.GetOrderByIdAsync(orderId);
        if (order == null)
            return RedirectToRoute(NopRouteNames.General.HOMEPAGE);

        if (!await CanAccessOrderAsync(order))
            return Challenge();

        if (order.PaymentStatus == PaymentStatus.Pending &&
            string.Equals(order.PaymentMethodSystemName, PayTrPaymentDefaults.SystemName, StringComparison.OrdinalIgnoreCase) &&
            await _payTrService.IsSuccessfulPaymentAsync(order))
            await RecordPaymentAsync(order.Id, order.AuthorizationTransactionId);

        if ((await _orders.GetByIdAsync(order.Id))?.PaymentStatus == PaymentStatus.Pending)
            _notificationService.WarningNotification("PayTR ödeme onayı bekleniyor.");
        return RedirectToRoute(NopRouteNames.Standard.ORDER_DETAILS, new { orderId = order.Id });
    }

    public async Task<IActionResult> Fail(int orderId)
    {
        var order = await _orderService.GetOrderByIdAsync(orderId);
        if (order == null)
            return RedirectToRoute(NopRouteNames.General.HOMEPAGE);

        if (!await CanAccessOrderAsync(order))
            return Challenge();

        _notificationService.ErrorNotification(await _localizationService.GetResourceAsync("Plugins.Payments.PayTr.PaymentFailed"));
        return RedirectToRoute(NopRouteNames.Standard.ORDER_DETAILS, new { orderId = order.Id });
    }

    #endregion
}
