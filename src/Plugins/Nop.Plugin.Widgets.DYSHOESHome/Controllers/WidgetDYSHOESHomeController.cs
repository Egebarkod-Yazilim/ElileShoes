using Microsoft.AspNetCore.Mvc;
using Nop.Plugin.Widgets.DYSHOESHome.Models;
using Nop.Services.Configuration;
using Nop.Services.Catalog;
using Nop.Services.Localization;
using Nop.Services.Messages;
using Nop.Services.Security;
using Nop.Web.Framework;
using Nop.Web.Framework.Controllers;
using Nop.Web.Framework.Mvc.Filters;

namespace Nop.Plugin.Widgets.DYSHOESHome.Controllers;

[AuthorizeAdmin]
[Area(AreaNames.ADMIN)]
[AutoValidateAntiforgeryToken]
public class WidgetDYSHOESHomeController : BasePluginController
{
    private const int CollectionSlots = 4;
    private const int PromoSlots = 2;
    private const int FeatureSlots = 4;
    private const int HeroSlots = DYSHOESHomeContentHelper.HeroBannerSlots;
    private const int ProductSectionSlots = DYSHOESHomeContentHelper.ProductSectionSlots;
    private const int CategoryTileSlots = DYSHOESHomeContentHelper.CategoryTileSlots;
    private const int WideBannerSlots = DYSHOESHomeContentHelper.WideBannerSlots;

    protected readonly ILocalizationService _localizationService;
    protected readonly INotificationService _notificationService;
    protected readonly ISettingService _settingService;
    protected readonly IProductService _productService;

    public WidgetDYSHOESHomeController(
        ILocalizationService localizationService,
        INotificationService notificationService,
        ISettingService settingService,
        IProductService productService)
    {
        _localizationService = localizationService;
        _notificationService = notificationService;
        _settingService = settingService;
        _productService = productService;
    }

    [CheckPermission(StandardPermission.Configuration.MANAGE_WIDGETS)]
    public async Task<IActionResult> Configure()
    {
        var settings = await _settingService.LoadSettingAsync<DYSHOESHomeSettings>();

        var model = new ConfigurationModel
        {
            ShowAnnouncement = settings.ShowAnnouncement,
            AnnouncementText = DYSHOESHomeContentHelper.NormalizeText(settings.AnnouncementText),
            AnnouncementLinkUrl = DYSHOESHomeContentHelper.NormalizeText(settings.AnnouncementLinkUrl),
            AnnouncementBackgroundColor = string.IsNullOrWhiteSpace(settings.AnnouncementBackgroundColor) ? "#14110f" : settings.AnnouncementBackgroundColor,
            AnnouncementTextColor = string.IsNullOrWhiteSpace(settings.AnnouncementTextColor) ? "#f3efe8" : settings.AnnouncementTextColor,
            AnnouncementSpeedSeconds = settings.AnnouncementSpeedSeconds <= 0 ? 32 : settings.AnnouncementSpeedSeconds,
            DrawerTabs = DYSHOESHomeContentHelper.ToModels(DYSHOESHomeContentHelper.DeserializeCards(settings.DrawerTabsJson), 4),
            ShowCollections = settings.ShowCollections,
            CollectionsTitle = DYSHOESHomeContentHelper.NormalizeText(settings.CollectionsTitle),
            Collections = DYSHOESHomeContentHelper.ToModels(DYSHOESHomeContentHelper.DeserializeCards(settings.CollectionsJson), CollectionSlots),
            ShowPromoBanners = settings.ShowPromoBanners,
            PromoBanners = DYSHOESHomeContentHelper.ToModels(DYSHOESHomeContentHelper.DeserializeCards(settings.PromoBannersJson), PromoSlots),
            ShowFeatures = settings.ShowFeatures,
            FeaturesTitle = DYSHOESHomeContentHelper.NormalizeText(settings.FeaturesTitle),
            Features = DYSHOESHomeContentHelper.ToModels(DYSHOESHomeContentHelper.DeserializeCards(settings.FeaturesJson), FeatureSlots),
            ShowProductsHeading = settings.ShowProductsHeading,
            ProductsTitle = DYSHOESHomeContentHelper.NormalizeText(settings.ProductsTitle),
            ProductsSubtitle = DYSHOESHomeContentHelper.NormalizeText(settings.ProductsSubtitle),
            ShowAboutTeaser = settings.ShowAboutTeaser,
            AboutTitle = DYSHOESHomeContentHelper.NormalizeText(settings.AboutTitle),
            AboutText = DYSHOESHomeContentHelper.NormalizeText(settings.AboutText),
            AboutPictureId = settings.AboutPictureId,
            AboutButtonText = DYSHOESHomeContentHelper.NormalizeText(settings.AboutButtonText),
            AboutButtonUrl = DYSHOESHomeContentHelper.NormalizeText(settings.AboutButtonUrl),
            ShowContactTeaser = settings.ShowContactTeaser,
            ContactTitle = DYSHOESHomeContentHelper.NormalizeText(settings.ContactTitle),
            ContactText = DYSHOESHomeContentHelper.NormalizeText(settings.ContactText),
            ContactButtonText = DYSHOESHomeContentHelper.NormalizeText(settings.ContactButtonText),
            ContactButtonUrl = DYSHOESHomeContentHelper.NormalizeText(settings.ContactButtonUrl),
            ShowNewModelsCarousel = settings.ShowNewModelsCarousel,
            NewModelsTitle = DYSHOESHomeContentHelper.NormalizeText(settings.NewModelsTitle),
            NewModelsEyebrow = DYSHOESHomeContentHelper.NormalizeText(settings.NewModelsEyebrow),
            NewModelsViewAllText = DYSHOESHomeContentHelper.NormalizeText(settings.NewModelsViewAllText),
            NewModelsCategoryId = settings.NewModelsCategoryId,
            NewModelsCategoryName = DYSHOESHomeContentHelper.NormalizeText(settings.NewModelsCategoryName),
            NewModelsCategorySlug = DYSHOESHomeContentHelper.NormalizeText(settings.NewModelsCategorySlug),
            UseDYSHOESHomepageLayout = settings.UseDYSHOESHomepageLayout,
            ShowHeroBanners = settings.ShowHeroBanners,
            HeroSliderAutoplay = settings.HeroSliderAutoplay,
            HeroSliderDelayMs = settings.HeroSliderDelayMs <= 0 ? 5000 : settings.HeroSliderDelayMs,
            HeroSliderLoop = settings.HeroSliderLoop,
            HeroSliderPagination = settings.HeroSliderPagination,
            HeroBanners = DYSHOESHomeContentHelper.ToModels(DYSHOESHomeContentHelper.DeserializeCards(settings.HeroBannersJson), HeroSlots),
            ProductSections = DYSHOESHomeContentHelper.ToProductSectionModels(DYSHOESHomeContentHelper.DeserializeProductSections(settings.ProductSectionsJson), ProductSectionSlots),
            ShowCategoryTiles = settings.ShowCategoryTiles,
            CategoryTiles = DYSHOESHomeContentHelper.ToModels(DYSHOESHomeContentHelper.DeserializeCards(settings.CategoryTilesJson), CategoryTileSlots),
            ShoeSizes = (settings.ShoeSizesCsv ?? "36,37,38,39,40").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList(),
            WideBanners = DYSHOESHomeContentHelper.ToModels(DYSHOESHomeContentHelper.DeserializeCards(settings.WideBannersJson), WideBannerSlots),
            ShowCategoryBanners = settings.ShowCategoryBanners,
            CategoryBannersInsertAfterIndex = settings.CategoryBannersInsertAfterIndex,
            CategoryBanners = DYSHOESHomeContentHelper.ToModels(DYSHOESHomeContentHelper.DeserializeCards(settings.CategoryBannersJson), DYSHOESHomeContentHelper.CategoryBannerSlots),
            ShowNewsletter = settings.ShowNewsletter,
            NewsletterTitle = DYSHOESHomeContentHelper.NormalizeText(settings.NewsletterTitle),
            NewsletterText = DYSHOESHomeContentHelper.NormalizeText(settings.NewsletterText)
        };

        await PrepareSelectedProductsAsync(model);
        return View("~/Plugins/Widgets.DYSHOESHome/Views/Configure.cshtml", model);
    }

    [HttpPost]
    [CheckPermission(StandardPermission.Configuration.MANAGE_WIDGETS)]
    public async Task<IActionResult> Configure(ConfigurationModel model)
    {
        if (!ModelState.IsValid)
        {
            // Preserve the posted values (notably newly uploaded picture IDs) when
            // validation fails, while restoring the fixed editor slot counts.
            model.Collections = DYSHOESHomeContentHelper.ToModels(model.Collections?.Select(ToContentCard).ToList() ?? [], CollectionSlots);
            model.DrawerTabs = DYSHOESHomeContentHelper.ToModels(model.DrawerTabs?.Select(ToContentCard).ToList() ?? [], 4);
            model.PromoBanners = DYSHOESHomeContentHelper.ToModels(model.PromoBanners?.Select(ToContentCard).ToList() ?? [], PromoSlots);
            model.Features = DYSHOESHomeContentHelper.ToModels(model.Features?.Select(ToContentCard).ToList() ?? [], FeatureSlots);
            model.HeroBanners = DYSHOESHomeContentHelper.ToModels(model.HeroBanners?.Select(ToContentCard).ToList() ?? [], HeroSlots);
            model.CategoryTiles = DYSHOESHomeContentHelper.ToModels(model.CategoryTiles?.Select(ToContentCard).ToList() ?? [], CategoryTileSlots);
            model.WideBanners = DYSHOESHomeContentHelper.ToModels(model.WideBanners?.Select(ToContentCard).ToList() ?? [], WideBannerSlots);
            model.CategoryBanners = DYSHOESHomeContentHelper.ToModels(model.CategoryBanners?.Select(ToContentCard).ToList() ?? [], DYSHOESHomeContentHelper.CategoryBannerSlots);

            await PrepareSelectedProductsAsync(model);
            return View("~/Plugins/Widgets.DYSHOESHome/Views/Configure.cshtml", model);
        }

        var settings = await _settingService.LoadSettingAsync<DYSHOESHomeSettings>();

        settings.ShowAnnouncement = model.ShowAnnouncement;
        settings.AnnouncementText = model.AnnouncementText ?? string.Empty;
        settings.AnnouncementLinkUrl = model.AnnouncementLinkUrl ?? string.Empty;
        settings.AnnouncementBackgroundColor = NormalizeColor(model.AnnouncementBackgroundColor, "#14110f");
        settings.AnnouncementTextColor = NormalizeColor(model.AnnouncementTextColor, "#f3efe8");
        settings.AnnouncementSpeedSeconds = Math.Clamp(model.AnnouncementSpeedSeconds <= 0 ? 32 : model.AnnouncementSpeedSeconds, 8, 120);
        settings.DrawerTabsJson = DYSHOESHomeContentHelper.SerializeCards(model.DrawerTabs);

        settings.ShowCollections = model.ShowCollections;
        settings.CollectionsTitle = model.CollectionsTitle ?? string.Empty;
        settings.CollectionsJson = DYSHOESHomeContentHelper.SerializeCards(model.Collections);

        settings.ShowPromoBanners = model.ShowPromoBanners;
        settings.PromoBannersJson = DYSHOESHomeContentHelper.SerializeCards(model.PromoBanners);

        settings.ShowFeatures = model.ShowFeatures;
        settings.FeaturesTitle = model.FeaturesTitle ?? string.Empty;
        settings.FeaturesJson = DYSHOESHomeContentHelper.SerializeCards(model.Features);

        settings.ShowProductsHeading = model.ShowProductsHeading;
        settings.ProductsTitle = model.ProductsTitle ?? string.Empty;
        settings.ProductsSubtitle = model.ProductsSubtitle ?? string.Empty;

        settings.ShowAboutTeaser = model.ShowAboutTeaser;
        settings.AboutTitle = model.AboutTitle ?? string.Empty;
        settings.AboutText = model.AboutText ?? string.Empty;
        settings.AboutPictureId = model.AboutPictureId;
        settings.AboutButtonText = model.AboutButtonText ?? string.Empty;
        settings.AboutButtonUrl = model.AboutButtonUrl ?? string.Empty;

        settings.ShowContactTeaser = model.ShowContactTeaser;
        settings.ContactTitle = model.ContactTitle ?? string.Empty;
        settings.ContactText = model.ContactText ?? string.Empty;
        settings.ContactButtonText = model.ContactButtonText ?? string.Empty;
        settings.ContactButtonUrl = model.ContactButtonUrl ?? string.Empty;

        settings.ShowNewModelsCarousel = model.ShowNewModelsCarousel;
        settings.NewModelsTitle = model.NewModelsTitle ?? string.Empty;
        settings.NewModelsEyebrow = model.NewModelsEyebrow ?? string.Empty;
        settings.NewModelsViewAllText = model.NewModelsViewAllText ?? string.Empty;
        settings.NewModelsCategoryId = model.NewModelsCategoryId;
        settings.NewModelsCategoryName = model.NewModelsCategoryName ?? string.Empty;
        settings.NewModelsCategorySlug = model.NewModelsCategorySlug ?? string.Empty;

        settings.UseDYSHOESHomepageLayout = model.UseDYSHOESHomepageLayout;
        settings.ShowHeroBanners = model.ShowHeroBanners;
        settings.HeroSliderAutoplay = model.HeroSliderAutoplay;
        settings.HeroSliderDelayMs = Math.Clamp(model.HeroSliderDelayMs <= 0 ? 5000 : model.HeroSliderDelayMs, 2000, 30000);
        settings.HeroSliderLoop = model.HeroSliderLoop;
        settings.HeroSliderPagination = model.HeroSliderPagination;
        settings.HeroBannersJson = DYSHOESHomeContentHelper.SerializeCards(model.HeroBanners);
        settings.ProductSectionsJson = DYSHOESHomeContentHelper.SerializeProductSections(model.ProductSections);
        settings.ShowCategoryTiles = model.ShowCategoryTiles;
        settings.ShoeSizesCsv = string.Join(',', (model.ShoeSizes ?? []).Select(size => size.Trim()).Where(size => int.TryParse(size, out var value) && value >= 16 && value <= 55).Distinct());
        if (model.CategoryTiles?.Count > 0)
            settings.CategoryTilesJson = DYSHOESHomeContentHelper.SerializeCards(model.CategoryTiles);
        settings.WideBannersJson = DYSHOESHomeContentHelper.SerializeCards(model.WideBanners);
        settings.ShowCategoryBanners = model.ShowCategoryBanners;
        settings.CategoryBannersInsertAfterIndex = model.CategoryBannersInsertAfterIndex;
        settings.CategoryBannersJson = DYSHOESHomeContentHelper.SerializeCards(model.CategoryBanners);
        settings.ShowNewsletter = model.ShowNewsletter;
        settings.NewsletterTitle = model.NewsletterTitle ?? string.Empty;
        settings.NewsletterText = model.NewsletterText ?? string.Empty;

        await _settingService.SaveSettingAsync(settings);
        await _settingService.ClearCacheAsync();

        _notificationService.SuccessNotification(await _localizationService.GetResourceAsync("Admin.Plugins.Saved"));

        return await Configure();
    }

    [HttpPost]
    [CheckPermission(StandardPermission.Configuration.MANAGE_WIDGETS)]
    public async Task<IActionResult> SearchCarouselProducts(string term)
    {
        term = term?.Trim() ?? string.Empty;
        if (term.Length < 3 || term.Length > 200)
            return Json(Array.Empty<object>());

        var products = await _productService.SearchProductsAsync(pageSize: 20,
            keywords: term, searchSku: true, showHidden: true);
        return Json(products.Where(p => !p.Deleted).Select(p => new
        {
            id = p.Id,
            name = p.Name,
            sku = p.Sku,
            published = p.Published
        }));
    }

    private async Task PrepareSelectedProductsAsync(ConfigurationModel model)
    {
        var ids = model.ProductSections.SelectMany(s => DYSHOESHomeContentHelper.ParseProductIds(s.ProductIdsCsv))
            .Distinct().ToArray();
        var products = (await _productService.GetProductsByIdsAsync(ids)).ToDictionary(p => p.Id);
        foreach (var section in model.ProductSections)
        {
            section.SelectedProducts = DYSHOESHomeContentHelper.ParseProductIds(section.ProductIdsCsv)
                .Select(id => products.TryGetValue(id, out var product)
                    ? new SelectedCarouselProductModel { Id = id, Name = product.Name + (product.Deleted ? " (Silinmiş)" : !product.Published ? " (Yayında değil)" : ""), Sku = product.Sku }
                    : new SelectedCarouselProductModel { Id = id, Name = "Ürün bulunamadı" })
                .ToList();
        }
    }

    protected static string NormalizeColor(string value, string fallback)
    {
        if (string.IsNullOrWhiteSpace(value))
            return fallback;

        value = value.Trim();
        if (!value.StartsWith('#'))
            value = "#" + value;

        return System.Text.RegularExpressions.Regex.IsMatch(value, "^#([0-9A-Fa-f]{3}|[0-9A-Fa-f]{6})$")
            ? value
            : fallback;
    }

    private static Nop.Plugin.Widgets.DYSHOESHome.Domain.ContentCard ToContentCard(ContentCardModel model)
    {
        return new Nop.Plugin.Widgets.DYSHOESHome.Domain.ContentCard
        {
            PictureId = model.PictureId,
            MobilePictureId = model.MobilePictureId,
            ImagePath = model.ImagePath ?? string.Empty,
            VideoDownloadId = model.VideoDownloadId,
            Title = model.Title ?? string.Empty,
            Subtitle = model.Subtitle ?? string.Empty,
            Text = model.Text ?? string.Empty,
            LinkUrl = model.LinkUrl ?? string.Empty,
            ButtonText = model.ButtonText ?? string.Empty,
            IsPublished = model.IsPublished,
            DisplayOrder = model.DisplayOrder,
            InsertAfterIndex = model.InsertAfterIndex
        };
    }
}

