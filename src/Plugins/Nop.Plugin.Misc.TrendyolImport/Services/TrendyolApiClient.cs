using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Xml.Linq;
using Nop.Services.Configuration;
using Nop.Services.Security;

namespace Nop.Plugin.Misc.TrendyolImport.Services;

public sealed class TrendyolApiClient
{
    private const int MaxAttempts = 4;
    private const int MaxImageBytes = 15 * 1024 * 1024;

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        PropertyNameCaseInsensitive = true,
        NumberHandling = JsonNumberHandling.AllowReadingFromString
    };

    private readonly HttpClient _httpClient;
    private readonly ISettingService _settingService;
    private readonly IEncryptionService _encryptionService;

    public TrendyolApiClient(HttpClient httpClient, ISettingService settingService, IEncryptionService encryptionService)
    {
        _httpClient = httpClient;
        _settingService = settingService;
        _encryptionService = encryptionService;
    }

    /// <summary>
    /// Lists approved contents. Trendyol allows page * size up to 10,000; beyond that pass <paramref name="nextPageToken"/>.
    /// </summary>
    public async Task<TrendyolContentPage> GetApprovedContentsPageAsync(int page, int size, string nextPageToken, CancellationToken cancellationToken)
    {
        var settings = await _settingService.LoadSettingAsync<TrendyolImportSettings>();
        var sellerId = settings.SellerId?.Trim();
        var apiKey = settings.ApiKey?.Trim();
        var apiSecret = string.IsNullOrWhiteSpace(settings.ApiSecret) ? null : _encryptionService.DecryptText(settings.ApiSecret);
        if (string.IsNullOrWhiteSpace(sellerId) || string.IsNullOrWhiteSpace(apiKey) || string.IsNullOrWhiteSpace(apiSecret))
            throw new InvalidOperationException("Trendyol Satıcı ID, API Key ve API Secret ayarlanmamış. Eklenti ayarlarını doldurun.");

        var query = new List<string> { $"size={size.ToString(CultureInfo.InvariantCulture)}" };
        query.Add(string.IsNullOrWhiteSpace(nextPageToken)
            ? $"page={page.ToString(CultureInfo.InvariantCulture)}"
            : $"nextPageToken={Uri.EscapeDataString(nextPageToken)}");

        var baseUrl = string.IsNullOrWhiteSpace(settings.BaseUrl) ? TrendyolImportDefaults.DefaultBaseUrl : settings.BaseUrl.Trim().TrimEnd('/');
        var path = string.Format(CultureInfo.InvariantCulture, TrendyolImportDefaults.ProductsPathFormat, Uri.EscapeDataString(sellerId));
        var url = $"{baseUrl}/{path}?{string.Join("&", query)}";
        var authorization = Convert.ToBase64String(Encoding.UTF8.GetBytes($"{apiKey}:{apiSecret}"));
        var integrator = string.IsNullOrWhiteSpace(settings.IntegratorName) ? "SelfIntegration" : settings.IntegratorName.Trim();
        var timeout = TimeSpan.FromSeconds(Math.Clamp(settings.RequestTimeoutSeconds, 5, 300));

        for (var attempt = 1; ; attempt++)
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, url);
            request.Headers.Authorization = new AuthenticationHeaderValue("Basic", authorization);
            // Trendyol rejects requests without "<sellerId> - <integrator>" user agent.
            request.Headers.TryAddWithoutValidation("User-Agent", $"{sellerId} - {integrator}");
            // Without this header an international storefront can answer with a dollar/euro converted price.
            // TR is the Turkish storefront; its salePrice and listPrice are Turkish Lira.
            request.Headers.TryAddWithoutValidation("storeFrontCode", "TR");
            request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
            request.Headers.AcceptLanguage.Add(new StringWithQualityHeaderValue("tr"));

            using var timeoutSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeoutSource.CancelAfter(timeout);
            HttpResponseMessage response;
            try
            {
                response = await _httpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, timeoutSource.Token);
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                if (attempt < MaxAttempts)
                    continue;
                throw new TimeoutException($"Trendyol API {timeout.TotalSeconds:0} saniyede yanıt vermedi.");
            }

            using (response)
            {
                if ((response.StatusCode == HttpStatusCode.TooManyRequests || (int)response.StatusCode >= 500) && attempt < MaxAttempts)
                {
                    var delay = response.Headers.RetryAfter?.Delta ?? TimeSpan.FromSeconds(Math.Pow(2, attempt));
                    await Task.Delay(delay, cancellationToken);
                    continue;
                }

                var body = await response.Content.ReadAsStringAsync(timeoutSource.Token);
                if (!response.IsSuccessStatusCode)
                    throw new InvalidOperationException(DescribeError(response.StatusCode, body));

                try
                {
                    return JsonSerializer.Deserialize<TrendyolContentPage>(body, JsonOptions) ?? new TrendyolContentPage();
                }
                catch (JsonException exception)
                {
                    throw new InvalidOperationException($"Trendyol yanıtı çözümlenemedi: {exception.Message}");
                }
            }
        }
    }

    /// <summary>
    /// TCMB forex selling rate: how many TRY one unit of the foreign currency costs.
    /// Used only when Trendyol explicitly returns a non-TRY price.
    /// </summary>
    public async Task<IReadOnlyDictionary<string, decimal>> GetTryPerUnitRatesAsync(CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "https://www.tcmb.gov.tr/kurlar/today.xml");
        request.Headers.TryAddWithoutValidation("User-Agent", "Mozilla/5.0 (compatible; nopCommerce Trendyol Import)");
        using var timeoutSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutSource.CancelAfter(TimeSpan.FromSeconds(20));
        using var response = await _httpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, timeoutSource.Token);
        var body = await response.Content.ReadAsStringAsync(timeoutSource.Token);
        if (!response.IsSuccessStatusCode)
            throw new InvalidOperationException($"TCMB kuru alınamadı ({(int)response.StatusCode}). Döviz fiyat TL'ye çevrilemediği için aktarım durduruldu.");

        var document = XDocument.Parse(body);
        var rates = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);
        foreach (var node in document.Descendants("Currency"))
        {
            var code = node.Attribute("CurrencyCode")?.Value?.Trim();
            if (string.IsNullOrEmpty(code))
                continue;
            if (!decimal.TryParse(node.Element("Unit")?.Value, NumberStyles.Number, CultureInfo.InvariantCulture, out var unit) || unit <= 0)
                unit = 1;
            if (!decimal.TryParse(node.Element("ForexSelling")?.Value, NumberStyles.Number, CultureInfo.InvariantCulture, out var selling) || selling <= 0)
                continue;
            rates[code] = selling / unit;
        }

        if (rates.Count == 0)
            throw new InvalidOperationException("TCMB kur listesi boş döndü. Döviz fiyat TL'ye çevrilemediği için aktarım durduruldu.");
        return rates;
    }

    public async Task<(byte[] Bytes, string MimeType)> DownloadImageAsync(string url, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.TryAddWithoutValidation("User-Agent", "Mozilla/5.0 (compatible; nopCommerce Trendyol Import)");
        using var timeoutSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutSource.CancelAfter(TimeSpan.FromSeconds(60));
        using var response = await _httpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, timeoutSource.Token);
        response.EnsureSuccessStatusCode();

        var mimeType = response.Content.Headers.ContentType?.MediaType;
        if (string.IsNullOrWhiteSpace(mimeType) || !mimeType.StartsWith("image/", StringComparison.OrdinalIgnoreCase))
            mimeType = GuessMimeType(url);
        if (response.Content.Headers.ContentLength > MaxImageBytes)
            throw new InvalidOperationException("Görsel 15 MB sınırını aşıyor.");

        var bytes = await response.Content.ReadAsByteArrayAsync(timeoutSource.Token);
        if (bytes.Length > MaxImageBytes)
            throw new InvalidOperationException("Görsel 15 MB sınırını aşıyor.");
        return (bytes, mimeType);
    }

    private static string GuessMimeType(string url)
    {
        var path = Uri.TryCreate(url, UriKind.Absolute, out var uri) ? uri.AbsolutePath : url;
        return Path.GetExtension(path).ToLowerInvariant() switch
        {
            ".png" => "image/png",
            ".webp" => "image/webp",
            ".gif" => "image/gif",
            _ => "image/jpeg"
        };
    }

    private static string DescribeError(HttpStatusCode statusCode, string body)
    {
        var detail = string.IsNullOrWhiteSpace(body) ? string.Empty : $" Yanıt: {(body.Length > 500 ? body[..500] + "..." : body)}";
        return statusCode switch
        {
            HttpStatusCode.Unauthorized => $"Trendyol kimlik doğrulaması başarısız (401). Satıcı ID, API Key ve API Secret değerlerini kontrol edin.{detail}",
            HttpStatusCode.Forbidden => $"Trendyol isteği reddetti (403). API bilgilerinin bu satıcıya ait olduğunu ve entegrasyon yetkisinin açık olduğunu kontrol edin.{detail}",
            HttpStatusCode.NotFound => $"Trendyol servis adresi bulunamadı (404). API temel adresini ve Satıcı ID'yi kontrol edin.{detail}",
            _ => $"Trendyol API hatası ({(int)statusCode}).{detail}"
        };
    }
}
