using Microsoft.AspNetCore.Mvc;
using Nop.Plugin.Misc.TrendyolImport.Models;
using Nop.Plugin.Misc.TrendyolImport.Services;
using Nop.Services.Configuration;
using Nop.Services.Localization;
using Nop.Services.Messages;
using Nop.Services.Security;
using Nop.Web.Framework;
using Nop.Web.Framework.Controllers;
using Nop.Web.Framework.Mvc.Filters;

namespace Nop.Plugin.Misc.TrendyolImport.Controllers;

[AuthorizeAdmin]
[Area(AreaNames.ADMIN)]
[AutoValidateAntiforgeryToken]
public class TrendyolImportController : BasePluginController
{
    private const string ConfigureView = "~/Plugins/Misc.TrendyolImport/Views/Configure.cshtml";
    private const string ImportStatusView = "~/Plugins/Misc.TrendyolImport/Views/ImportStatus.cshtml";

    private readonly IEncryptionService _encryptionService;
    private readonly ILocalizationService _localizationService;
    private readonly INotificationService _notificationService;
    private readonly ISettingService _settingService;
    private readonly TrendyolApiClient _apiClient;
    private readonly TrendyolProductImportJobQueue _jobQueue;

    public TrendyolImportController(IEncryptionService encryptionService,
        ILocalizationService localizationService,
        INotificationService notificationService,
        ISettingService settingService,
        TrendyolApiClient apiClient,
        TrendyolProductImportJobQueue jobQueue)
    {
        _encryptionService = encryptionService;
        _localizationService = localizationService;
        _notificationService = notificationService;
        _settingService = settingService;
        _apiClient = apiClient;
        _jobQueue = jobQueue;
    }

    [CheckPermission(StandardPermission.Configuration.MANAGE_PLUGINS)]
    public async Task<IActionResult> Configure()
    {
        var settings = await _settingService.LoadSettingAsync<TrendyolImportSettings>();
        return View(ConfigureView, new ConfigurationModel
        {
            BaseUrl = settings.BaseUrl,
            SellerId = settings.SellerId,
            ApiKey = settings.ApiKey,
            ApiSecretConfigured = !string.IsNullOrWhiteSpace(settings.ApiSecret),
            IntegratorName = settings.IntegratorName,
            RequestTimeoutSeconds = settings.RequestTimeoutSeconds,
            IncludeArchived = settings.IncludeArchived,
            UnpublishMissingProducts = settings.UnpublishMissingProducts,
            MatchExistingBySku = settings.MatchExistingBySku,
            PublishNewProducts = settings.PublishNewProducts,
            CreateMissingCategories = settings.CreateMissingCategories,
            VariantAttributeNames = settings.VariantAttributeNames,
            SyncName = settings.SyncName,
            SyncDescriptions = settings.SyncDescriptions,
            SyncPrice = settings.SyncPrice,
            SyncStock = settings.SyncStock,
            SyncVatRate = settings.SyncVatRate,
            SyncVariants = settings.SyncVariants,
            SyncCategory = settings.SyncCategory,
            SyncManufacturer = settings.SyncManufacturer,
            SyncPictures = settings.SyncPictures,
            SyncSpecificationAttributes = settings.SyncSpecificationAttributes,
            ExcludedSpecificationAttributeNames = settings.ExcludedSpecificationAttributeNames
        });
    }

    [HttpPost]
    [CheckPermission(StandardPermission.Configuration.MANAGE_PLUGINS)]
    public async Task<IActionResult> Configure(ConfigurationModel model)
    {
        var settings = await _settingService.LoadSettingAsync<TrendyolImportSettings>();
        if (string.IsNullOrWhiteSpace(model.ApiSecret) && string.IsNullOrWhiteSpace(settings.ApiSecret))
            ModelState.AddModelError(nameof(model.ApiSecret), "API Secret zorunludur.");

        if (!ModelState.IsValid)
        {
            model.ApiSecretConfigured = !string.IsNullOrWhiteSpace(settings.ApiSecret);
            return View(ConfigureView, model);
        }

        settings.BaseUrl = model.BaseUrl.Trim().TrimEnd('/');
        settings.SellerId = model.SellerId.Trim();
        settings.ApiKey = model.ApiKey.Trim();
        if (!string.IsNullOrWhiteSpace(model.ApiSecret))
            settings.ApiSecret = _encryptionService.EncryptText(model.ApiSecret.Trim());
        settings.IntegratorName = string.IsNullOrWhiteSpace(model.IntegratorName) ? "SelfIntegration" : model.IntegratorName.Trim();
        settings.RequestTimeoutSeconds = model.RequestTimeoutSeconds;
        settings.IncludeArchived = model.IncludeArchived;
        settings.UnpublishMissingProducts = model.UnpublishMissingProducts;
        settings.MatchExistingBySku = model.MatchExistingBySku;
        settings.PublishNewProducts = model.PublishNewProducts;
        settings.CreateMissingCategories = model.CreateMissingCategories;
        settings.VariantAttributeNames = model.VariantAttributeNames?.Trim() ?? string.Empty;
        settings.SyncName = model.SyncName;
        settings.SyncDescriptions = model.SyncDescriptions;
        settings.SyncPrice = model.SyncPrice;
        settings.SyncStock = model.SyncStock;
        settings.SyncVatRate = model.SyncVatRate;
        settings.SyncVariants = model.SyncVariants;
        settings.SyncCategory = model.SyncCategory;
        settings.SyncManufacturer = model.SyncManufacturer;
        settings.SyncPictures = model.SyncPictures;
        settings.SyncSpecificationAttributes = model.SyncSpecificationAttributes;
        settings.ExcludedSpecificationAttributeNames = model.ExcludedSpecificationAttributeNames?.Trim() ?? string.Empty;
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
            var page = await _apiClient.GetApprovedContentsPageAsync(0, 1, null, HttpContext.RequestAborted);
            _notificationService.SuccessNotification($"Trendyol bağlantısı başarılı. Onaylı ürün içeriği sayısı: {page.TotalElements}.");
        }
        catch (Exception exception)
        {
            _notificationService.ErrorNotification($"Trendyol bağlantı kontrolü başarısız: {exception.Message}");
        }

        return RedirectToAction(nameof(Configure));
    }

    [HttpPost]
    [CheckPermission(StandardPermission.Catalog.PRODUCTS_IMPORT_EXPORT)]
    public IActionResult ImportProducts()
    {
        var job = _jobQueue.Start();
        return RedirectToAction(nameof(ImportStatus), new { id = job.Id });
    }

    [CheckPermission(StandardPermission.Catalog.PRODUCTS_IMPORT_EXPORT)]
    public IActionResult ImportStatus(Guid? id)
    {
        var job = _jobQueue.GetCurrent();
        if (id.HasValue && id.Value != Guid.Empty && job.Id != id.Value)
            return RedirectToAction(nameof(ImportStatus));

        return View(ImportStatusView, job);
    }
}
