using Nop.Services.Helpers;
using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Nop.Core;
using Nop.Core.Domain.Orders;
using Nop.Core.Domain.Payments;
using Nop.Plugin.Payments.PayTr.Models;
using Nop.Services.Catalog;
using Nop.Services.Common;
using Nop.Services.Configuration;
using Nop.Services.Orders;
using Nop.Services.Payments;

namespace Nop.Plugin.Payments.PayTr.Services;

/// <summary>
/// PayTR iFrame API service
/// </summary>
public class PayTrService
{
    #region Fields

    protected static readonly JsonSerializerOptions BasketJsonOptions = new()
    {
        // Match PHP json_encode / PayTR samples (keep UTF-8 chars, don't \u-escape)
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    protected readonly IAddressService _addressService;
    protected readonly IHttpClientFactory _httpClientFactory;
    protected readonly IOrderService _orderService;
    protected readonly IProductService _productService;
    protected readonly ISettingService _settingService;
    protected readonly IStoreContext _storeContext;
    protected readonly IWebHelper _webHelper;

    #endregion

    #region Ctor

    public PayTrService(IAddressService addressService,
        IHttpClientFactory httpClientFactory,
        IOrderService orderService,
        IProductService productService,
        ISettingService settingService,
        IStoreContext storeContext,
        IWebHelper webHelper)
    {
        _addressService = addressService;
        _httpClientFactory = httpClientFactory;
        _orderService = orderService;
        _productService = productService;
        _settingService = settingService;
        _storeContext = storeContext;
        _webHelper = webHelper;
    }

    #endregion

    #region Utilities

    protected static string ComputeHmac(string data, string merchantKey)
    {
        var keyBytes = Encoding.UTF8.GetBytes(merchantKey);
        var dataBytes = Encoding.UTF8.GetBytes(data);

        using var hmac = new HMACSHA256(keyBytes);
        return Convert.ToBase64String(hmac.ComputeHash(dataBytes));
    }

    protected static string ComputePayTrToken(string hashString, string merchantKey, string merchantSalt)
    {
        // Token request: HMACSHA256(merchant_id+...+test_mode+merchant_salt, key=merchant_key)
        return ComputeHmac(hashString + merchantSalt, merchantKey);
    }

    protected static string GetMerchantOrderId(Order order)
    {
        // Must stay unique per payment attempt; alphanumeric only
        return $"INR{order.Id}X{Guid.NewGuid():N}";
    }

    protected static int? ParseOrderIdFromMerchantOid(string merchantOid)
    {
        if (string.IsNullOrEmpty(merchantOid) || !merchantOid.StartsWith("INR", StringComparison.OrdinalIgnoreCase))
            return null;

        var digits = new string(merchantOid.Skip(3).TakeWhile(char.IsDigit).ToArray());
        return int.TryParse(digits, out var orderId) ? orderId : null;
    }

    /// <summary>
    /// PayTR rejects local/private/malformed IPs with the same "paytr_token gecersiz" message.
    /// Take the first public IPv4 when proxies send X-Forwarded-For lists.
    /// </summary>
    protected static string NormalizeUserIp(string rawIp)
    {
        if (string.IsNullOrWhiteSpace(rawIp))
            return string.Empty;

        foreach (var part in rawIp.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var candidate = part;

            // Strip :port from IPv4
            if (candidate.Count(c => c == ':') == 1)
            {
                var host = candidate.Split(':')[0];
                if (IPAddress.TryParse(host, out var maybeV4) &&
                    maybeV4.AddressFamily == AddressFamily.InterNetwork)
                {
                    candidate = host;
                }
            }

            if (!IPAddress.TryParse(candidate, out var address))
                continue;

            if (address.AddressFamily == AddressFamily.InterNetwork)
                return address.ToString();

            // Keep a single IPv6 if no IPv4 is present (PayTR allows up to ~39-45 chars)
            if (address.AddressFamily == AddressFamily.InterNetworkV6)
                return address.ToString();
        }

        return rawIp.Split(',')[0].Trim();
    }

    protected static bool IsNonPublicIp(string ip)
    {
        if (ip is "127.0.0.1" or "::1")
            return true;

        if (!IPAddress.TryParse(ip, out var address))
            return true;

        if (address.AddressFamily != AddressFamily.InterNetwork)
            return false;

        var bytes = address.GetAddressBytes();
        // 10.0.0.0/8
        if (bytes[0] == 10)
            return true;
        // 192.168.0.0/16
        if (bytes[0] == 192 && bytes[1] == 168)
            return true;
        // 172.16.0.0/12
        if (bytes[0] == 172 && bytes[1] >= 16 && bytes[1] <= 31)
            return true;

        return false;
    }

    protected static string NormalizePayTrCurrency(string orderCurrencyCode, string settingsCurrency)
    {
        var code = (orderCurrencyCode ?? settingsCurrency ?? "TL").Trim().ToUpperInvariant();

        return code switch
        {
            "TRY" => "TL",
            "TL" or "EUR" or "USD" or "GBP" or "RUB" => code,
            _ => string.IsNullOrWhiteSpace(settingsCurrency) ? "TL" : settingsCurrency.Trim().ToUpperInvariant() switch
            {
                "TRY" => "TL",
                var c => c
            }
        };
    }

    protected async Task<PayTrPaymentSettings> GetSettingsAsync(int? storeId = null)
    {
        // Public requests must use current store (not admin store-scope cookie)
        var id = storeId ?? (await _storeContext.GetCurrentStoreAsync()).Id;
        return await _settingService.LoadSettingAsync<PayTrPaymentSettings>(id);
    }

    #endregion

    #region Methods

    /// <summary>
    /// Creates a PayTR iframe token for the specified order
    /// </summary>
    public virtual async Task<PayTrCreateTokenResult> CreateTokenAsync(Order order)
    {
        ArgumentNullException.ThrowIfNull(order);

        var settings = await GetSettingsAsync(order.StoreId);
        var result = new PayTrCreateTokenResult();

        var merchantId = settings.MerchantId?.Trim();
        var merchantKey = settings.MerchantKey?.Trim();
        var merchantSalt = settings.MerchantSalt?.Trim();

        if (string.IsNullOrWhiteSpace(merchantId) ||
            string.IsNullOrWhiteSpace(merchantKey) ||
            string.IsNullOrWhiteSpace(merchantSalt))
        {
            result.ErrorMessage = "PayTR merchant credentials are not configured.";
            return result;
        }

        var billingAddress = await _addressService.GetAddressByIdAsync(order.BillingAddressId);
        if (billingAddress == null)
        {
            result.ErrorMessage = "Billing address not found.";
            return result;
        }

        var userIp = NormalizeUserIp(_webHelper.GetCurrentIpAddress());
        if (string.IsNullOrWhiteSpace(userIp) || IsNonPublicIp(userIp))
        {
            result.ErrorMessage =
                "PayTR token request failed: invalid customer IP for PayTR (local/private IP). " +
                $"Detected IP: '{userIp}'. Check reverse proxy / X-Forwarded-For on IIS/Cloudflare.";
            return result;
        }

        var merchantOid = GetMerchantOrderId(order);
        var email = billingAddress.Email?.Trim();
        if (string.IsNullOrWhiteSpace(email))
        {
            result.ErrorMessage = "Customer email not found.";
            return result;
        }

        var paymentAmount = Convert.ToInt32(Math.Round(order.OrderTotal * 100, MidpointRounding.AwayFromZero));
        if (paymentAmount <= 0)
        {
            result.ErrorMessage = "PayTR payment amount must be greater than zero.";
            return result;
        }

        var userBasketJson = await BuildUserBasketJsonAsync(order);
        var userBasketBase64 = Convert.ToBase64String(Encoding.UTF8.GetBytes(userBasketJson));

        var noInstallment = settings.NoInstallment.ToString(CultureInfo.InvariantCulture);
        var maxInstallment = settings.MaxInstallment.ToString(CultureInfo.InvariantCulture);
        var currency = NormalizePayTrCurrency(order.CustomerCurrencyCode, settings.Currency);
        var testMode = settings.TestMode ? "1" : "0";
        var debugOn = settings.DebugOn ? "1" : "0";
        var timeoutLimit = settings.TimeoutLimit > 0
            ? settings.TimeoutLimit.ToString(CultureInfo.InvariantCulture)
            : "30";
        var language = string.IsNullOrWhiteSpace(settings.Language) ? "tr" : settings.Language.Trim();

        var userName = $"{billingAddress.FirstName} {billingAddress.LastName}".Trim();
        if (string.IsNullOrWhiteSpace(userName))
            userName = "Customer";

        var userAddress = billingAddress.Address1?.Trim();
        if (string.IsNullOrWhiteSpace(userAddress))
            userAddress = billingAddress.City ?? "Address";

        var userPhone = billingAddress.PhoneNumber?.Trim();
        if (string.IsNullOrWhiteSpace(userPhone))
            userPhone = "0000000000";

        // Same base64 basket value must be used in hash and POST body (PayTR official samples)
        var hashString = string.Concat(
            merchantId,
            userIp,
            merchantOid,
            email,
            paymentAmount.ToString(CultureInfo.InvariantCulture),
            userBasketBase64,
            noInstallment,
            maxInstallment,
            currency,
            testMode);

        var paytrToken = ComputePayTrToken(hashString, merchantKey, merchantSalt);
        var storeLocation = _webHelper.GetStoreLocation();

        var formValues = new Dictionary<string, string>
        {
            ["merchant_id"] = merchantId,
            ["user_ip"] = userIp,
            ["merchant_oid"] = merchantOid,
            ["email"] = email,
            ["payment_amount"] = paymentAmount.ToString(CultureInfo.InvariantCulture),
            ["paytr_token"] = paytrToken,
            ["user_basket"] = userBasketBase64,
            ["debug_on"] = debugOn,
            ["no_installment"] = noInstallment,
            ["max_installment"] = maxInstallment,
            ["user_name"] = userName.Length > 60 ? userName[..60] : userName,
            ["user_address"] = userAddress.Length > 400 ? userAddress[..400] : userAddress,
            ["user_phone"] = userPhone.Length > 20 ? userPhone[..20] : userPhone,
            ["merchant_ok_url"] = $"{storeLocation}PaymentPayTr/Success?orderId={order.Id}",
            ["merchant_fail_url"] = $"{storeLocation}PaymentPayTr/Fail?orderId={order.Id}",
            ["timeout_limit"] = timeoutLimit,
            ["currency"] = currency,
            ["test_mode"] = testMode,
            ["lang"] = language
        };

        using var client = _httpClientFactory.CreateClient();
        using var content = new FormUrlEncodedContent(formValues);

        using var response = await client.PostAsync("https://www.paytr.com/odeme/api/get-token", content);
        var responseBody = await response.Content.ReadAsStringAsync();

        if (!response.IsSuccessStatusCode)
        {
            result.ErrorMessage = $"PayTR API error: {responseBody}";
            return result;
        }

        using var jsonDocument = JsonDocument.Parse(responseBody);
        var root = jsonDocument.RootElement;

        if (root.TryGetProperty("status", out var statusElement) &&
            statusElement.GetString() == "success" &&
            root.TryGetProperty("token", out var tokenElement))
        {
            // Keep last merchant_oid for support/debug
            order.AuthorizationTransactionId = merchantOid;
            await _orderService.UpdateOrderAsync(order);

            result.Success = true;
            result.Token = tokenElement.GetString() ?? string.Empty;
            return result;
        }

        var reason = root.TryGetProperty("reason", out var reasonElement)
            ? reasonElement.GetString()
            : responseBody;

        result.ErrorMessage =
            $"PayTR token request failed: {reason} " +
            $"(merchant_id={merchantId}, oid={merchantOid}, ip={userIp}, currency={currency}, test_mode={testMode}, amount={paymentAmount})";
        return result;
    }

    /// <summary>
    /// Validates PayTR callback hash.
    /// Official formula is HMAC(merchant_oid + merchant_salt + status + total_amount), not the token-request hash.
    /// </summary>
    public virtual async Task<bool> ValidateCallbackHashAsync(string merchantOid, string status, string totalAmount, string hash, int storeId)
    {
        var settings = await GetSettingsAsync(storeId);

        var merchantKey = settings.MerchantKey?.Trim();
        var merchantSalt = settings.MerchantSalt?.Trim();

        if (string.IsNullOrWhiteSpace(merchantKey) || string.IsNullOrWhiteSpace(merchantSalt) || string.IsNullOrWhiteSpace(hash))
            return false;

        var hashString = string.Concat(merchantOid, merchantSalt, status, totalAmount);
        var token = ComputeHmac(hashString, merchantKey);

        return string.Equals(token, hash.Trim(), StringComparison.Ordinal);
    }

    /// <summary>
    /// Asks PayTR whether this merchant order has a successful payment.
    /// </summary>
    public virtual async Task<bool> IsSuccessfulPaymentAsync(Order order)
    {
        ArgumentNullException.ThrowIfNull(order);

        var merchantOid = order.AuthorizationTransactionId?.Trim();
        if (string.IsNullOrWhiteSpace(merchantOid))
            return false;

        var settings = await GetSettingsAsync(order.StoreId);
        var merchantId = settings.MerchantId?.Trim();
        var merchantKey = settings.MerchantKey?.Trim();
        var merchantSalt = settings.MerchantSalt?.Trim();

        if (string.IsNullOrWhiteSpace(merchantId) ||
            string.IsNullOrWhiteSpace(merchantKey) ||
            string.IsNullOrWhiteSpace(merchantSalt))
            return false;

        var paytrToken = ComputeHmac(string.Concat(merchantId, merchantOid, merchantSalt), merchantKey);
        var formValues = new Dictionary<string, string>
        {
            ["merchant_id"] = merchantId,
            ["merchant_oid"] = merchantOid,
            ["paytr_token"] = paytrToken
        };

        using var client = _httpClientFactory.CreateClient();
        using var content = new FormUrlEncodedContent(formValues);
        using var response = await client.PostAsync("https://www.paytr.com/odeme/durum-sorgu", content);
        var responseBody = await response.Content.ReadAsStringAsync();

        if (!response.IsSuccessStatusCode || string.IsNullOrWhiteSpace(responseBody))
            return false;

        using var jsonDocument = JsonDocument.Parse(responseBody);
        return jsonDocument.RootElement.TryGetProperty("status", out var statusElement) &&
               string.Equals(statusElement.GetString(), "success", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Refunds all or part of a successful PayTR transaction.
    /// </summary>
    public virtual async Task<RefundPaymentResult> RefundAsync(Order order, decimal amountToRefund, bool isPartialRefund)
    {
        ArgumentNullException.ThrowIfNull(order);

        var result = new RefundPaymentResult();
        var merchantOid = order.CaptureTransactionId;
        if (string.IsNullOrWhiteSpace(merchantOid))
        {
            // Legacy orders stored only the most recent attempt.
            if (!await IsSuccessfulPaymentAsync(order))
            {
                result.AddError("İade için başarılı PayTR işlem numarası doğrulanamadı.");
                return result;
            }
            merchantOid = order.AuthorizationTransactionId.Trim();
        }

        if (amountToRefund <= decimal.Zero || amountToRefund > order.OrderTotal - order.RefundedAmount)
        {
            result.AddError("İade tutarı siparişin kalan tahsil edilmiş tutarından büyük veya geçersiz.");
            return result;
        }

        var settings = await GetSettingsAsync(order.StoreId);
        var merchantId = settings.MerchantId?.Trim();
        var merchantKey = settings.MerchantKey?.Trim();
        var merchantSalt = settings.MerchantSalt?.Trim();
        if (string.IsNullOrWhiteSpace(merchantId) ||
            string.IsNullOrWhiteSpace(merchantKey) ||
            string.IsNullOrWhiteSpace(merchantSalt))
        {
            result.AddError("PayTR mağaza bilgileri yapılandırılmamış.");
            return result;
        }

        var returnAmount = amountToRefund.ToString("0.00", CultureInfo.InvariantCulture);
        var tokenData = string.Concat(merchantId, merchantOid, returnAmount, merchantSalt);
        var formValues = new Dictionary<string, string>
        {
            ["merchant_id"] = merchantId,
            ["merchant_oid"] = merchantOid,
            ["return_amount"] = returnAmount,
            ["paytr_token"] = ComputeHmac(tokenData, merchantKey)
        };

        using var client = _httpClientFactory.CreateClient();
        using var content = new FormUrlEncodedContent(formValues);
        using var response = await client.PostAsync("https://www.paytr.com/odeme/iade", content);
        var responseBody = await response.Content.ReadAsStringAsync();
        if (!response.IsSuccessStatusCode)
        {
            result.AddError($"PayTR iade API HTTP {(int)response.StatusCode}: {responseBody}");
            return result;
        }

        try
        {
            using var jsonDocument = JsonDocument.Parse(responseBody);
            var root = jsonDocument.RootElement;
            if (root.TryGetProperty("status", out var statusElement) &&
                string.Equals(statusElement.GetString(), "success", StringComparison.OrdinalIgnoreCase))
            {
                result.NewPaymentStatus = isPartialRefund ? PaymentStatus.PartiallyRefunded : PaymentStatus.Refunded;
                return result;
            }

            var errorNumber = root.TryGetProperty("err_no", out var errorNumberElement)
                ? errorNumberElement.ToString()
                : null;
            var errorMessage = root.TryGetProperty("err_msg", out var errorMessageElement)
                ? errorMessageElement.ToString()
                : responseBody;
            result.AddError(string.IsNullOrWhiteSpace(errorNumber)
                ? $"PayTR iade talebini reddetti: {errorMessage}"
                : $"PayTR iade talebini reddetti ({errorNumber}): {errorMessage}");
        }
        catch (JsonException)
        {
            result.AddError("PayTR iade yanıtı okunamadı.");
        }

        return result;
    }

    /// <summary>
    /// Gets order id from PayTR merchant order id
    /// </summary>
    public virtual int? GetOrderIdFromMerchantOid(string merchantOid)
    {
        return ParseOrderIdFromMerchantOid(merchantOid);
    }

    /// <summary>
    /// Builds PayTR user basket JSON
    /// </summary>
    protected virtual async Task<string> BuildUserBasketJsonAsync(Order order)
    {
        var basketItems = new List<object[]>();
        var orderItems = await _orderService.GetOrderItemsAsync(order.Id);

        foreach (var orderItem in orderItems)
        {
            var product = await _productService.GetProductByIdAsync(orderItem.ProductId);
            var productName = product?.Name ?? $"Product #{orderItem.ProductId}";
            var unitPrice = orderItem.Quantity > 0
                ? (orderItem.PriceInclTax / orderItem.Quantity).ToString("0.00", CultureInfo.InvariantCulture)
                : orderItem.UnitPriceInclTax.ToString("0.00", CultureInfo.InvariantCulture);

            basketItems.Add([productName, unitPrice, orderItem.Quantity]);
        }

        if (!basketItems.Any())
            basketItems.Add(["Order", order.OrderTotal.ToString("0.00", CultureInfo.InvariantCulture), 1]);

        return JsonSerializer.Serialize(basketItems, BasketJsonOptions);
    }

    #endregion
}
