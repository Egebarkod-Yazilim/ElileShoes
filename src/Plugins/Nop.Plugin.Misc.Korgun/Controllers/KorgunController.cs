using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.Text.Json;
using System.Text.Json.Nodes;
using Nop.Plugin.Misc.Korgun.Models;
using Nop.Plugin.Misc.Korgun.Services;
using Nop.Services.Configuration;
using Nop.Services.Localization;
using Nop.Services.Messages;
using Nop.Services.Security;
using Nop.Web.Framework;
using Nop.Web.Framework.Controllers;
using Nop.Web.Framework.Mvc.Filters;

namespace Nop.Plugin.Misc.Korgun.Controllers;

[AuthorizeAdmin]
[Area(AreaNames.ADMIN)]
[AutoValidateAntiforgeryToken]
public class KorgunController : BasePluginController
{
    private readonly ISettingService _settingService;
    private readonly INotificationService _notificationService;
    private readonly ILocalizationService _localizationService;
    private readonly KorgunApiClient _apiClient;
    private readonly IEncryptionService _encryptionService;
    private readonly KorgunProductImportJobQueue _importJobQueue;

    public KorgunController(ISettingService settingService, INotificationService notificationService,
        ILocalizationService localizationService, KorgunApiClient apiClient, IEncryptionService encryptionService,
        KorgunProductImportJobQueue importJobQueue)
    {
        _settingService = settingService;
        _notificationService = notificationService;
        _localizationService = localizationService;
        _apiClient = apiClient;
        _encryptionService = encryptionService;
        _importJobQueue = importJobQueue;
    }

    [CheckPermission(StandardPermission.Configuration.MANAGE_PLUGINS)]
    public async Task<IActionResult> Configure()
    {
        var settings = await _settingService.LoadSettingAsync<KorgunSettings>();
        return View("~/Plugins/Misc.Korgun/Views/Configure.cshtml", new ConfigurationModel
        {
            BaseUrl = settings.BaseUrl,
            Email = settings.Email,
            PasswordConfigured = !string.IsNullOrWhiteSpace(settings.Password),
            RequestTimeoutSeconds = settings.RequestTimeoutSeconds,
            SyncName = settings.SyncName,
            SyncDescriptions = settings.SyncDescriptions,
            SyncPrice = settings.SyncPrice,
            SyncVatRate = settings.SyncVatRate,
            SyncStock = settings.SyncStock,
            SyncVariants = settings.SyncVariants,
            SyncCategory = settings.SyncCategory,
            SyncManufacturer = settings.SyncManufacturer,
            SyncPictures = settings.SyncPictures,
            UseCdnPictures = settings.UseCdnPictures,
            CdnBaseUrl = settings.CdnBaseUrl,
            CdnCompanyName = settings.CdnCompanyName,
            CdnImageSourceUrl = settings.CdnImageSourceUrl,
            SyncPublicationStatus = settings.SyncPublicationStatus,
            EndpointCount = _apiClient.Endpoints.Count
        });
    }

    [CheckPermission(StandardPermission.Configuration.MANAGE_PLUGINS)]
    public IActionResult Data() => View("~/Plugins/Misc.Korgun/Views/Data.cshtml", CreateDataModel());

    [HttpPost]
    [CheckPermission(StandardPermission.Configuration.MANAGE_PLUGINS)]
    public async Task<IActionResult> Data(DataExplorerModel model)
    {
        model.AvailableEndpoints = _apiClient.Endpoints.ToList();
        var endpoint = _apiClient.Endpoints.FirstOrDefault(item => item.Operation == model.Operation);
        if (endpoint is null)
        {
            model.Error = "Seçilen Korgün servisi bulunamadı.";
            return View("~/Plugins/Misc.Korgun/Views/Data.cshtml", model);
        }

        PopulateEndpointHelp(model, endpoint);
        if ((endpoint.Method == "POST" || endpoint.Path == "/api/Trendyol/PullProductions") && !model.ConfirmMutation)
        {
            model.Error = "Bu işlemi göndermeden önce Korgün tarafında işlem yapılabileceğini onaylayın.";
            return View("~/Plugins/Misc.Korgun/Views/Data.cshtml", model);
        }

        try
        {
            var query = ParseQueryParameters(model.QueryParameters);
            JsonNode body = null;
            if (!string.IsNullOrWhiteSpace(model.RequestBodyJson))
                body = JsonNode.Parse(model.RequestBodyJson);
            var result = await _apiClient.ExecuteAsync(endpoint.Operation, query, body);
            var json = result?.ToJsonString(new JsonSerializerOptions { WriteIndented = true }) ?? "null";
            model.ResponseJson = json.Length > 100_000
                ? json[..100_000] + Environment.NewLine + "... Yanıt 100 KB sınırında kesildi. Daha küçük PageSize ile yeniden deneyin."
                : json;
        }
        catch (Exception exception)
        {
            model.Error = exception.Message;
        }

        return View("~/Plugins/Misc.Korgun/Views/Data.cshtml", model);
    }

    [HttpPost]
    [CheckPermission(StandardPermission.Configuration.MANAGE_PLUGINS)]
    public async Task<IActionResult> Configure(ConfigurationModel model)
    {
        if (!ModelState.IsValid)
        {
            model.EndpointCount = _apiClient.Endpoints.Count;
            var currentSettings = await _settingService.LoadSettingAsync<KorgunSettings>();
            model.PasswordConfigured = !string.IsNullOrWhiteSpace(currentSettings.Password);
            return View("~/Plugins/Misc.Korgun/Views/Configure.cshtml", model);
        }

        var settings = await _settingService.LoadSettingAsync<KorgunSettings>();
        if (!string.Equals(settings.CdnBaseUrl?.TrimEnd('/'), model.CdnBaseUrl?.TrimEnd('/'), StringComparison.OrdinalIgnoreCase) ||
            !string.Equals(settings.CdnCompanyName, model.CdnCompanyName, StringComparison.OrdinalIgnoreCase) ||
            !string.Equals(settings.CdnImageSourceUrl?.TrimEnd('/'), model.CdnImageSourceUrl?.TrimEnd('/'), StringComparison.OrdinalIgnoreCase))
        {
            settings.CdnCompanyCreated = false;
        }
        settings.BaseUrl = model.BaseUrl.Trim().TrimEnd('/');
        settings.Email = model.Email.Trim();
        settings.RequestTimeoutSeconds = model.RequestTimeoutSeconds;
        settings.SyncName = model.SyncName;
        settings.SyncDescriptions = model.SyncDescriptions;
        settings.SyncPrice = model.SyncPrice;
        settings.SyncVatRate = model.SyncVatRate;
        settings.SyncStock = model.SyncStock;
        settings.SyncVariants = model.SyncVariants;
        settings.SyncCategory = model.SyncCategory;
        settings.SyncManufacturer = model.SyncManufacturer;
        settings.SyncPictures = model.SyncPictures;
        settings.UseCdnPictures = model.UseCdnPictures;
        settings.CdnBaseUrl = model.CdnBaseUrl.Trim().TrimEnd('/');
        settings.CdnCompanyName = model.CdnCompanyName.Trim();
        settings.CdnImageSourceUrl = model.CdnImageSourceUrl?.Trim().TrimEnd('/') ?? string.Empty;
        settings.SyncPublicationStatus = model.SyncPublicationStatus;
        if (!string.IsNullOrWhiteSpace(model.Password))
            settings.Password = _encryptionService.EncryptText(model.Password);
        await _settingService.SaveSettingAsync(settings);
        _notificationService.SuccessNotification(await _localizationService.GetResourceAsync("Admin.Plugins.Saved"));
        return RedirectToAction(nameof(Configure));
    }

    [HttpPost]
    [CheckPermission(StandardPermission.Configuration.MANAGE_PLUGINS)]
    public async Task<IActionResult> TestConnection()
    {
        try
        {
            var message = await _apiClient.TestConnectionAsync();
            _notificationService.SuccessNotification(message);
        }
        catch (Exception exception)
        {
            _notificationService.ErrorNotification($"Korgün API bağlantı kontrolü başarısız: {exception.Message}");
        }

        return RedirectToAction(nameof(Configure));
    }

    [HttpPost]
    [CheckPermission(StandardPermission.Catalog.PRODUCTS_IMPORT_EXPORT)]
    public IActionResult ImportProducts()
    {
        var job = _importJobQueue.Start();
        return RedirectToAction(nameof(ImportStatus), new { id = job.Id });
    }

    [CheckPermission(StandardPermission.Catalog.PRODUCTS_VIEW)]
    public IActionResult ImportStatus(Guid id)
    {
        var job = _importJobQueue.GetCurrent();
        if (id != Guid.Empty && job.Id != id)
            return NotFound();

        if (job.State is "Running" or "Queued")
            Response.Headers["Refresh"] = "5";

        return View("~/Plugins/Misc.Korgun/Views/ImportStatus.cshtml", new ProductImportStatusModel
        {
            State = job.State,
            Message = job.Message,
            Processed = job.Processed,
            Total = job.Total,
            Created = job.Created,
            Updated = job.Updated,
            Skipped = job.Skipped,
            Failed = job.Failed,
            Errors = job.Errors.ToList()
        });
    }

    private DataExplorerModel CreateDataModel()
    {
        var model = new DataExplorerModel
        {
            AvailableEndpoints = _apiClient.Endpoints.ToList(),
            Operation = "GET /api/StockCards/GetAll",
            QueryParameters = "PageNumber=1\nPageSize=50\nIsPaged=true"
        };
        PopulateEndpointHelp(model, model.AvailableEndpoints.FirstOrDefault(endpoint => endpoint.Operation == model.Operation));
        return model;
    }

    private static void PopulateEndpointHelp(DataExplorerModel model, KorgunEndpoint endpoint)
    {
        if (endpoint is null)
            return;
        model.Method = endpoint.Method;
        model.HasBody = endpoint.HasBody;
        model.RequiresConfirmation = endpoint.Method == "POST" || endpoint.Path == "/api/Trendyol/PullProductions";
        model.BodySchema = endpoint.BodySchema;
        model.BodyTemplateJson = endpoint.BodyTemplateJson;
        var queryParameters = endpoint.Parameters.Where(name => name != "body").ToArray();
        var required = new HashSet<string>(endpoint.RequiredParameters.Where(name => name != "body"), StringComparer.OrdinalIgnoreCase);
        model.ParameterHelp = queryParameters.Length == 0
            ? "Sorgu parametresi yok."
            : string.Join(Environment.NewLine, queryParameters.Select(name => $"{name}{(required.Contains(name) ? " (zorunlu)" : " (isteğe bağlı)")}"));
    }

    private static IReadOnlyDictionary<string, string> ParseQueryParameters(string input)
    {
        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var line in (input ?? string.Empty).Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var separator = line.IndexOf('=');
            if (separator <= 0)
                throw new ArgumentException($"Parametre satırı 'Ad=Değer' biçiminde olmalı: {line}");
            var name = line[..separator].Trim();
            var value = line[(separator + 1)..].Trim();
            if (!result.TryAdd(name, value))
                throw new ArgumentException($"'{name}' parametresi birden fazla yazılmış.");
        }
        return result;
    }
}
