using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Nop.Services.Configuration;
using Nop.Services.Security;

namespace Nop.Plugin.Misc.Korgun.Services;

/// <summary>Authenticated access to every operation published in the supplied Korgün Swagger contract.</summary>
public sealed class KorgunApiClient
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web) { PropertyNameCaseInsensitive = true };
    private readonly HttpClient _httpClient;
    private readonly ISettingService _settingService;
    private readonly IEncryptionService _encryptionService;
    private readonly SemaphoreSlim _tokenLock = new(1, 1);
    private string _token;

    public KorgunApiClient(HttpClient httpClient, ISettingService settingService, IEncryptionService encryptionService)
    {
        _httpClient = httpClient;
        _settingService = settingService;
        _encryptionService = encryptionService;
    }

    public IReadOnlyList<KorgunEndpoint> Endpoints => KorgunEndpoints.All;

    public IReadOnlyList<KorgunEndpoint> ReadEndpoints => KorgunEndpoints.All
        .Where(endpoint => endpoint.Method == "GET" && endpoint.Path != "/api/Trendyol/PullProductions")
        .ToArray();

    public async Task<(byte[] Bytes, string ContentType)> DownloadImageAsync(Uri imageUri, int maxBytes, CancellationToken cancellationToken = default)
    {
        var settings = await _settingService.LoadSettingAsync<KorgunSettings>();
        EnsureConfigured(settings);
        var baseUri = EnsureTrailingSlash(settings.BaseUrl.Trim());
        if (!string.Equals(imageUri.Authority, baseUri.Authority, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Authenticated Korgün image requests must use the configured API host and port.");

        await EnsureTokenAsync(settings, baseUri, cancellationToken);
        using var request = new HttpRequestMessage(HttpMethod.Get, imageUri);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("image/*"));
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _token);
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(Math.Clamp(settings.RequestTimeoutSeconds, 1, 300)));
        using var response = await _httpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, timeout.Token);
        response.EnsureSuccessStatusCode();
        if (response.Content.Headers.ContentLength > maxBytes)
            return (null, null);

        await using var stream = await response.Content.ReadAsStreamAsync(timeout.Token);
        using var buffer = new MemoryStream();
        var chunk = new byte[81920];
        int read;
        while ((read = await stream.ReadAsync(chunk, timeout.Token)) > 0)
        {
            if (buffer.Length + read > maxBytes)
                return (null, null);
            await buffer.WriteAsync(chunk.AsMemory(0, read), timeout.Token);
        }
        return (buffer.ToArray(), response.Content.Headers.ContentType?.MediaType?.ToLowerInvariant());
    }

    public async Task<JsonNode> ExecuteAsync(string operation, IReadOnlyDictionary<string, string> query = null, JsonNode body = null, CancellationToken cancellationToken = default)
    {
        var endpoint = KorgunEndpoints.All.FirstOrDefault(item => string.Equals(item.Operation, operation, StringComparison.OrdinalIgnoreCase));
        if (endpoint is null)
            throw new ArgumentException($"Unknown Korgün operation '{operation}'. Use one of the operations in Endpoints.", nameof(operation));

        query ??= new Dictionary<string, string>();
        var allowed = new HashSet<string>(endpoint.Parameters, StringComparer.OrdinalIgnoreCase);
        var unknown = query.Keys.FirstOrDefault(key => !allowed.Contains(key));
        if (unknown is not null)
            throw new ArgumentException($"'{unknown}' is not a query parameter for {operation}.", nameof(query));

        foreach (var required in endpoint.RequiredParameters)
            if (!query.ContainsKey(required) && !(required.Equals("body", StringComparison.OrdinalIgnoreCase) && body is not null))
                throw new ArgumentException($"Required parameter '{required}' is missing for {operation}.", nameof(query));
        if (endpoint.HasBody && body is null)
            throw new ArgumentException($"A JSON body is required for {operation}.", nameof(body));

        var settings = await _settingService.LoadSettingAsync<KorgunSettings>();
        EnsureConfigured(settings);
        var baseUri = EnsureTrailingSlash(settings.BaseUrl.Trim());
        var requestUri = BuildUri(baseUri, endpoint.Path, query);
        var isLogin = endpoint.Path.Equals("/api/Account/Login", StringComparison.OrdinalIgnoreCase);
        if (!isLogin)
            await EnsureTokenAsync(settings, baseUri, cancellationToken);

        var response = await SendAsync(endpoint, requestUri, body, isLogin ? null : _token, settings, cancellationToken);
        if (response.StatusCode == HttpStatusCode.Unauthorized && !isLogin)
        {
            _token = null;
            await EnsureTokenAsync(settings, baseUri, cancellationToken, forceLogin: true);
            response.Dispose();
            response = await SendAsync(endpoint, requestUri, body, _token, settings, cancellationToken);
        }

        using (response)
        {
            var content = await response.Content.ReadAsStringAsync(cancellationToken);
            if (!response.IsSuccessStatusCode)
                throw new HttpRequestException($"Korgün API returned {(int)response.StatusCode} ({response.ReasonPhrase}): {Limit(content)}", null, response.StatusCode);
            if (string.IsNullOrWhiteSpace(content))
                return null;
            try { return JsonNode.Parse(content); }
            catch (JsonException) { return JsonValue.Create(content); }
        }
    }

    public async Task<string> TestConnectionAsync(CancellationToken cancellationToken = default)
    {
        var settings = await _settingService.LoadSettingAsync<KorgunSettings>();
        EnsureConfigured(settings);
        var baseUri = EnsureTrailingSlash(settings.BaseUrl.Trim());
        _token = null;
        await EnsureTokenAsync(settings, baseUri, cancellationToken, forceLogin: true);
        return "Korgün API bağlantısı ve kimlik doğrulama başarılı.";
    }

    private async Task EnsureTokenAsync(KorgunSettings settings, Uri baseUri, CancellationToken cancellationToken, bool forceLogin = false)
    {
        if (!forceLogin && !string.IsNullOrWhiteSpace(_token))
            return;
        await _tokenLock.WaitAsync(cancellationToken);
        try
        {
            if (!forceLogin && !string.IsNullOrWhiteSpace(_token))
                return;
            var loginPath = KorgunEndpoints.All.Single(item => item.Path == "/api/Account/Login");
            var query = new Dictionary<string, string> { ["Email"] = settings.Email, ["Password"] = _encryptionService.DecryptText(settings.Password) };
            using var response = await SendAsync(loginPath, BuildUri(baseUri, loginPath.Path, query), null, null, settings, cancellationToken);
            var content = await response.Content.ReadAsStringAsync(cancellationToken);
            if (!response.IsSuccessStatusCode)
                throw new HttpRequestException($"Korgün login failed ({(int)response.StatusCode}): {Limit(content)}", null, response.StatusCode);
            var token = JsonNode.Parse(content)?["token"]?.GetValue<string>();
            if (string.IsNullOrWhiteSpace(token))
                throw new InvalidOperationException("Korgün login response did not contain a token.");
            _token = token;
        }
        finally { _tokenLock.Release(); }
    }

    private async Task<HttpResponseMessage> SendAsync(KorgunEndpoint endpoint, Uri uri, JsonNode body, string token, KorgunSettings settings, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(new HttpMethod(endpoint.Method), uri);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        if (!string.IsNullOrWhiteSpace(token))
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        if (body is not null)
            request.Content = new StringContent(body.ToJsonString(JsonOptions), Encoding.UTF8, "application/json");
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(Math.Clamp(settings.RequestTimeoutSeconds, 1, 300)));
        return await _httpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, timeout.Token);
    }

    private static Uri BuildUri(Uri baseUri, string path, IReadOnlyDictionary<string, string> query)
    {
        var builder = new UriBuilder(new Uri(baseUri, path.TrimStart('/')));
        builder.Query = string.Join("&", query.Select(pair => $"{Uri.EscapeDataString(pair.Key)}={Uri.EscapeDataString(pair.Value ?? string.Empty)}"));
        return builder.Uri;
    }

    private static Uri EnsureTrailingSlash(string url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
            throw new InvalidOperationException("Korgün Base URL must be a valid HTTP or HTTPS URL.");
        return new Uri(uri.AbsoluteUri.TrimEnd('/') + "/");
    }

    private static void EnsureConfigured(KorgunSettings settings)
    {
        if (string.IsNullOrWhiteSpace(settings.BaseUrl) || string.IsNullOrWhiteSpace(settings.Email) || string.IsNullOrWhiteSpace(settings.Password))
            throw new InvalidOperationException("Set the Korgün API URL, email and password on the plugin configuration page first.");
    }

    private static string Limit(string value) => value?.Length > 1200 ? value[..1200] : value ?? string.Empty;
}
