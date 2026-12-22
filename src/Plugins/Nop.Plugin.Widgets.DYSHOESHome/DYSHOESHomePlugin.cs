using Nop.Services.Helpers;
using System.Text.Json;
using Nop.Core;
using Nop.Core.Domain.Catalog;
using Nop.Core.Domain.Media;
using Nop.Core.Domain;
using Nop.Core.Infrastructure;
using Nop.Core.Domain.Cms;
using Nop.Plugin.Widgets.DYSHOESHome.Components;
using Nop.Plugin.Widgets.DYSHOESHome.Domain;
using Nop.Plugin.Widgets.DYSHOESHome.Models;
using Nop.Services.Catalog;
using Nop.Services.Cms;
using Nop.Services.Configuration;
using Nop.Services.Localization;
using Nop.Services.Media;
using Nop.Services.Plugins;
using Nop.Services.Seo;
using Nop.Web.Framework.Infrastructure;

namespace Nop.Plugin.Widgets.DYSHOESHome;

public class DYSHOESHomePlugin : BasePlugin, IWidgetPlugin
{
    protected readonly ILocalizationService _localizationService;
    protected readonly ISettingService _settingService;
    protected readonly IWebHelper _webHelper;
    protected readonly WidgetSettings _widgetSettings;
    protected readonly ICategoryService _categoryService;
    protected readonly IProductService _productService;
    protected readonly IProductAttributeService _productAttributeService;
    protected readonly IPictureService _pictureService;
    protected readonly IUrlRecordService _urlRecordService;
    protected readonly INopFileProvider _fileProvider;

    public DYSHOESHomePlugin(
        ILocalizationService localizationService,
        ISettingService settingService,
        IWebHelper webHelper,
        WidgetSettings widgetSettings,
        ICategoryService categoryService,
        IProductService productService,
        IProductAttributeService productAttributeService,
        IPictureService pictureService,
        IUrlRecordService urlRecordService,
        INopFileProvider fileProvider)
    {
        _localizationService = localizationService;
        _settingService = settingService;
        _webHelper = webHelper;
        _widgetSettings = widgetSettings;
        _categoryService = categoryService;
        _productService = productService;
        _productAttributeService = productAttributeService;
        _pictureService = pictureService;
        _urlRecordService = urlRecordService;
        _fileProvider = fileProvider;
    }

    public Task<IList<string>> GetWidgetZonesAsync()
    {
        return Task.FromResult<IList<string>>(new List<string>
        {
            DYSHOESHomeWidgetZones.HomepageBody,
            DYSHOESHomeWidgetZones.Announcement,
            DYSHOESHomeWidgetZones.DrawerTabs,
            PublicWidgetZones.HomepageBeforeCategories,
            PublicWidgetZones.HomepageBeforeProducts,
            PublicWidgetZones.HomepageBeforeBestSellers,
            DYSHOESHomeWidgetZones.ProductsHeading,
            PublicWidgetZones.HomepageBottom
        });
    }

    public override string GetConfigurationPageUrl()
    {
        return _webHelper.GetStoreLocation() + "Admin/WidgetDYSHOESHome/Configure";
    }

    public Type GetWidgetViewComponent(string widgetZone)
    {
        if (string.Equals(widgetZone, DYSHOESHomeWidgetZones.HomepageBody, StringComparison.OrdinalIgnoreCase))
            return typeof(DYSHOESHomepageViewComponent);

        return typeof(WidgetDYSHOESHomeViewComponent);
    }

    public override async Task InstallAsync()
    {
        await _settingService.SaveSettingAsync(CreateDefaultSettings());
        await EnsureDYSHOESThemeAsync();
        await EnsureWidgetActiveAsync();
        await SeedCatalogProductsWhenCatalogIsEmptyAsync();
        await _localizationService.AddOrUpdateLocaleResourceAsync(DYSHOESHomeContentHelper.GetLocaleResources());
        await base.InstallAsync();
    }

    public override async Task UpdateAsync(string currentVersion, string targetVersion)
    {
        var settings = await _settingService.LoadSettingAsync<DYSHOESHomeSettings>();
        var defaults = CreateDefaultSettings();

        if (string.IsNullOrWhiteSpace(settings.AnnouncementText))
            settings.AnnouncementText = defaults.AnnouncementText;
        if (string.IsNullOrWhiteSpace(settings.AnnouncementBackgroundColor))
            settings.AnnouncementBackgroundColor = defaults.AnnouncementBackgroundColor;
        if (string.IsNullOrWhiteSpace(settings.AnnouncementTextColor))
            settings.AnnouncementTextColor = defaults.AnnouncementTextColor;
        if (settings.AnnouncementSpeedSeconds <= 0)
            settings.AnnouncementSpeedSeconds = defaults.AnnouncementSpeedSeconds;
        if (string.IsNullOrWhiteSpace(settings.PromoBannersJson) || settings.PromoBannersJson == "[]")
            settings.PromoBannersJson = defaults.PromoBannersJson;
        if (string.IsNullOrWhiteSpace(settings.FeaturesJson) || settings.FeaturesJson == "[]")
            settings.FeaturesJson = defaults.FeaturesJson;
        if (string.IsNullOrWhiteSpace(settings.ProductsTitle))
            settings.ProductsTitle = defaults.ProductsTitle;
        if (string.IsNullOrWhiteSpace(settings.ProductsSubtitle))
            settings.ProductsSubtitle = defaults.ProductsSubtitle;
        if (string.IsNullOrWhiteSpace(settings.NewModelsTitle))
            settings.NewModelsTitle = defaults.NewModelsTitle;
        if (string.IsNullOrWhiteSpace(settings.NewModelsCategorySlug))
            settings.NewModelsCategorySlug = defaults.NewModelsCategorySlug;
        if (string.IsNullOrWhiteSpace(settings.ProductSectionsJson) || settings.ProductSectionsJson == "[]")
            settings.ProductSectionsJson = defaults.ProductSectionsJson;
        if (string.IsNullOrWhiteSpace(settings.HeroBannersJson) || settings.HeroBannersJson == "[]")
            settings.HeroBannersJson = defaults.HeroBannersJson;
        if (string.IsNullOrWhiteSpace(settings.CategoryTilesJson) || settings.CategoryTilesJson == "[]")
        {
            settings.CategoryTilesJson = defaults.CategoryTilesJson;
            settings.ShowCategoryTiles = true;
        }
        else
        {
            settings.CategoryTilesJson = DYSHOESHomeContentHelper.EnsureCategoryTileImages(
                settings.CategoryTilesJson,
                defaults.CategoryTilesJson);
            if (!settings.ShowCategoryTiles)
                settings.ShowCategoryTiles = true;
        }
        if (string.IsNullOrWhiteSpace(settings.WideBannersJson) || settings.WideBannersJson == "[]")
            settings.WideBannersJson = defaults.WideBannersJson;
        else
        {
            var wideBanners = DYSHOESHomeContentHelper.DeserializeCards(settings.WideBannersJson);
            var legacyWideBanner = wideBanners.FirstOrDefault(banner =>
                banner.Subtitle?.Contains("Doğal Dokular", StringComparison.OrdinalIgnoreCase) == true
                || banner.Subtitle?.Contains("Stil Sahibi Terlikler", StringComparison.OrdinalIgnoreCase) == true);
            if (legacyWideBanner is not null)
            {
                legacyWideBanner.Title = "Elile Shoes";
                legacyWideBanner.Subtitle = "Yeni sezonun deri modellerini keşfedin.";
                legacyWideBanner.LinkUrl = "/loafer";
                settings.WideBannersJson = JsonSerializer.Serialize(wideBanners);
            }
        }
        if (string.IsNullOrWhiteSpace(settings.CategoryBannersJson) || settings.CategoryBannersJson == "[]")
        {
            settings.CategoryBannersJson = defaults.CategoryBannersJson;
            settings.ShowCategoryBanners = true;
            settings.CategoryBannersInsertAfterIndex = defaults.CategoryBannersInsertAfterIndex;
        }
        else
        {
            var existingBanners = DYSHOESHomeContentHelper.DeserializeCards(settings.CategoryBannersJson);
            if (existingBanners.Count != DYSHOESHomeContentHelper.CategoryBannerSlots
                || existingBanners.Any(b =>
                    string.Equals(b.Title, "Loafer", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(b.Title, "Terlik", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(b.Title, "Spor Ayakkabı", StringComparison.OrdinalIgnoreCase)
                    || (b.ImagePath?.Contains("cat-spor.jpg", StringComparison.OrdinalIgnoreCase) ?? false)
                    || (b.ImagePath?.Contains("cat-loafer.jpg", StringComparison.OrdinalIgnoreCase) ?? false)
                    || (b.ImagePath?.Contains("cat-terlik.jpg", StringComparison.OrdinalIgnoreCase) ?? false)))
            {
                settings.CategoryBannersJson = defaults.CategoryBannersJson;
                settings.ShowCategoryBanners = true;
            }
        }
        if (settings.ProductSectionsJson?.Contains("DYSHOES - Çok Satanlar", StringComparison.Ordinal) == true
            || settings.ProductSectionsJson?.Contains("Bahara Geçiş", StringComparison.Ordinal) == true)
        {
            settings.ProductSectionsJson = defaults.ProductSectionsJson;
            settings.WideBannersJson = defaults.WideBannersJson;
        }
        settings.ProductSectionsJson = settings.ProductSectionsJson?.Replace(
            "DYSHOES - Yeni Eklenen Modeller",
            "Elile Shoes - Yeni Eklenen Modeller",
            StringComparison.Ordinal);
        if (string.Equals(settings.FeaturesTitle, "Neden DYSHOES?", StringComparison.Ordinal))
            settings.FeaturesTitle = "Neden Elile Shoes?";
        if (!string.IsNullOrWhiteSpace(settings.AboutText))
            settings.AboutText = settings.AboutText.Replace("DYSHOES", "Elile Shoes", StringComparison.Ordinal);

        var productSections = DYSHOESHomeContentHelper.EnsureLoaferSection(
            DYSHOESHomeContentHelper.DeserializeProductSections(settings.ProductSectionsJson));
        if (!productSections.Any(section => string.Equals(section.ProductSource, "BestSellers", StringComparison.OrdinalIgnoreCase)))
        {
            var order = productSections.Count == 0 ? 1 : productSections.Min(section => section.DisplayOrder);
            productSections.Insert(Math.Min(1, productSections.Count), new ProductSectionConfig
            {
                Show = true,
                Title = "Elile Shoes - Çok Satanlar",
                Eyebrow = "En çok sipariş edilenler",
                ProductSource = "BestSellers",
                ProductCount = 20,
                SlidesPerView = 5,
                ViewAllUrl = "/kadin",
                ViewAllText = "Tümünü gör",
                DisplayOrder = order
            });
            for (var i = 0; i < productSections.Count; i++)
                productSections[i].DisplayOrder = i + 1;
        }
        settings.ProductSectionsJson = JsonSerializer.Serialize(productSections);

        if (string.IsNullOrWhiteSpace(settings.NewsletterTitle))
            settings.NewsletterTitle = defaults.NewsletterTitle;
        if (string.IsNullOrWhiteSpace(settings.NewsletterText))
            settings.NewsletterText = defaults.NewsletterText;

        settings.HeroBannersJson = DYSHOESHomePictureHelper.MigrateLegacyImagePaths(settings.HeroBannersJson);
        settings.CategoryTilesJson = DYSHOESHomePictureHelper.MigrateLegacyImagePaths(settings.CategoryTilesJson);
        settings.WideBannersJson = DYSHOESHomePictureHelper.MigrateLegacyImagePaths(settings.WideBannersJson);
        settings.CategoryBannersJson = DYSHOESHomePictureHelper.MigrateLegacyImagePaths(settings.CategoryBannersJson);
        settings.CollectionsJson = DYSHOESHomePictureHelper.MigrateLegacyImagePaths(settings.CollectionsJson);
        settings.PromoBannersJson = DYSHOESHomePictureHelper.MigrateLegacyImagePaths(settings.PromoBannersJson);

        await _settingService.SaveSettingAsync(settings);
        await EnsureDYSHOESThemeAsync();
        await EnsureWidgetActiveAsync();
        await SeedCatalogProductsWhenCatalogIsEmptyAsync();
        await _localizationService.AddOrUpdateLocaleResourceAsync(DYSHOESHomeContentHelper.GetLocaleResources());
        await base.UpdateAsync(currentVersion, targetVersion);
    }

    public override async Task UninstallAsync()
    {
        await _settingService.DeleteSettingAsync<DYSHOESHomeSettings>();

        if (_widgetSettings.ActiveWidgetSystemNames.Contains(PluginDescriptor.SystemName))
        {
            _widgetSettings.ActiveWidgetSystemNames.Remove(PluginDescriptor.SystemName);
            await _settingService.SaveSettingAsync(_widgetSettings);
        }

        await _localizationService.DeleteLocaleResourcesAsync("Plugins.Widgets.DYSHOESHome");
        await base.UninstallAsync();
    }

    public bool HideInWidgetList => false;

    protected async Task EnsureWidgetActiveAsync()
    {
        if (_widgetSettings.ActiveWidgetSystemNames.Contains(PluginDescriptor.SystemName))
            return;

        _widgetSettings.ActiveWidgetSystemNames.Add(PluginDescriptor.SystemName);
        await _settingService.SaveSettingAsync(_widgetSettings);
    }

    protected async Task EnsureDYSHOESThemeAsync()
    {
        var storeSettings = await _settingService.LoadSettingAsync<StoreInformationSettings>();
        if (string.Equals(storeSettings.DefaultStoreTheme, "DYSHOES", StringComparison.Ordinal))
            return;

        storeSettings.DefaultStoreTheme = "DYSHOES";
        await _settingService.SaveSettingAsync(storeSettings);
    }

    protected async Task SeedCatalogProductsAsync()
    {
        var categories = await _categoryService.GetAllCategoriesAsync(showHidden: true);
        var seededCategories = new[]
        {
            (Name: "Loafer Ayakkabı", Slug: "loafer"),
            (Name: "Stiletto", Slug: "stiletto"),
            (Name: "Topuklu Sandalet", Slug: "topuklu-sandalet"),
            (Name: "Bot & Bootie", Slug: "bot-bootie")
        };

        var categoryMap = new Dictionary<string, Category>(StringComparer.OrdinalIgnoreCase);
        foreach (var item in seededCategories)
        {
            var category = categories.FirstOrDefault(c =>
                !c.Deleted && string.Equals(c.Name, item.Name, StringComparison.OrdinalIgnoreCase));
            if (category is null)
            {
                category = new Category
                {
                    Name = item.Name,
                    CategoryTemplateId = 1,
                    ParentCategoryId = 0,
                    PageSize = 12,
                    AllowCustomersToSelectPageSize = true,
                    PageSizeOptions = "6, 3, 9",
                    ShowOnHomepage = false,
                    PriceRangeFiltering = true,
                    PriceFrom = 0,
                    PriceTo = 20000,
                    ManuallyPriceRange = true,
                    Published = true,
                    Deleted = false,
                    DisplayOrder = categories.Count + categoryMap.Count + 1,
                    CreatedOnUtc = DateTime.UtcNow,
                    UpdatedOnUtc = DateTime.UtcNow
                };
                await _categoryService.InsertCategoryAsync(category);
                categories.Add(category);
            }

            await _urlRecordService.SaveSlugAsync(category, item.Slug, 0);
            categoryMap[item.Name] = category;
        }

        var products = new[]
        {
            new SeedProduct("ELILE-7085-012-LACIVERT", "Hakiki Deri Yumuşak Tabanlı 36 Numaradan 41 Numaraya Kadar Loafer Ayakkabı Lacivert", "Loafer Ayakkabı", "elile-loafer-lacivert.jpeg", 5499m, 0m, "Hakiki deri, yumuşak tabanlı lacivert loafer ayakkabı. 36–41 numara aralığı.", "/hakiki-deri-yumusak-tabanli-36-numaradan-41-numaraya-kadar-loafer-ayakkabi-lacivert", new[] { "36", "37", "38", "39", "40", "41" }),
            new SeedProduct("ELILE-7298-797-VIZON", "Hakiki Deri Stiletto 35-36-37-38-39-40-41-42-43 Numara Kadın Ayakkabı Vizon Rugan", "Stiletto", "elile-stiletto-vizon-rugan.jpeg", 4799.20m, 5999m, "Hakiki deri vizon rugan stiletto. 35–43 numara aralığı.", "/hakiki-deri-stiletto-35-36-37-38-39-40-41-42-43-numara-kadin-ayakkabi-vizon-rugan", new[] { "35", "36", "37", "38", "39", "40", "41", "42", "43" }),
            new SeedProduct("ELILE-7320-040-SIYAH", "Hakiki Deri 34-35 Numaradan 41 Numaraya Kadar Topuklu Sandalet Siyah", "Topuklu Sandalet", "elile-topuklu-sandalet-siyah.jpeg", 4399.20m, 5499m, "Hakiki deri siyah topuklu sandalet. 9,5 cm topuk ve 34–41 numara aralığı.", "/hakiki-deri-34-35-numaradan-41-numaraya-kadar-topuklu-sandalet-siyah", new[] { "34", "35", "36", "37", "38", "39", "40", "41" }),
            new SeedProduct("ELILE-7368-116-TABA", "Hakiki Deri Rahat Kolay Giyim Günlük Bot Taba", "Bot & Bootie", "elile-bot-taba.jpeg", 6799m, 0m, "Günlük kullanım için hakiki deri taba bot. Fermuarlı, 35–41 numara aralığı.", "/hakiki-deri-rahat-kolay-giyim-gunluk-bot-taba", new[] { "35", "36", "37", "38", "39", "40", "41" })
        };

        var sizeAttribute = (await _productAttributeService.GetAllProductAttributesAsync(name: "Numara"))
            .FirstOrDefault(attribute => string.Equals(attribute.Name, "Numara", StringComparison.OrdinalIgnoreCase));
        if (sizeAttribute is null)
        {
            sizeAttribute = new ProductAttribute
            {
                Name = "Numara",
                Description = "Ayakkabı numarasını seçin."
            };
            await _productAttributeService.InsertProductAttributeAsync(sizeAttribute);
        }

        var sectionCategories = new Dictionary<string, (string Title, string Slug, string ViewAllUrl)>(StringComparer.OrdinalIgnoreCase)
        {
            ["ELILE-7085-012-LACIVERT"] = ("Loafer Ayakkabılar", "loafer", "/loafer"),
            ["ELILE-7298-797-VIZON"] = ("Stiletto Modelleri", "stiletto", "/stiletto"),
            ["ELILE-7320-040-SIYAH"] = ("Topuklu Sandaletler", "topuklu-sandalet", "/topuklu-sandalet"),
            ["ELILE-7368-116-TABA"] = ("Bot & Bootie", "bot-bootie", "/bot-bootie")
        };

        foreach (var item in products)
        {
            var product = await _productService.GetProductBySkuAsync(item.Sku);
            if (product is null)
            {
                product = new Product
                {
                    ProductType = ProductType.SimpleProduct,
                    VisibleIndividually = true,
                    Name = item.Name,
                    Sku = item.Sku,
                    ShortDescription = item.Description,
                    FullDescription = $"<p>{item.Description}</p>",
                    ProductTemplateId = 1,
                    ShowOnHomepage = true,
                    AllowCustomerReviews = true,
                    IsShipEnabled = true,
                    TaxCategoryId = 5,
                    ManageInventoryMethod = ManageInventoryMethod.DontManageStock,
                    Price = item.Price,
                    OldPrice = item.OldPrice,
                    Published = true,
                    Deleted = false,
                    DisplayOrder = Array.IndexOf(products, item) + 1,
                    CreatedOnUtc = DateTime.UtcNow,
                    UpdatedOnUtc = DateTime.UtcNow
                };
                await _productService.InsertProductAsync(product);
                await _urlRecordService.SaveSlugAsync(product, item.Slug, 0);
            }
            else
            {
                product.Name = item.Name;
                product.ShortDescription = item.Description;
                product.FullDescription = $"<p>{item.Description}</p>";
                product.Price = item.Price;
                product.OldPrice = item.OldPrice;
                product.Published = true;
                product.ShowOnHomepage = true;
                product.UpdatedOnUtc = DateTime.UtcNow;
                await _productService.UpdateProductAsync(product);
            }

            await _urlRecordService.SaveSlugAsync(product, item.Slug.TrimStart('/'), 0);

            var category = categoryMap[item.CategoryName];
            var mappings = await _categoryService.GetProductCategoriesByProductIdAsync(product.Id, showHidden: true);
            if (!mappings.Any(mapping => mapping.CategoryId == category.Id))
            {
                await _categoryService.InsertProductCategoryAsync(new ProductCategory
                {
                    ProductId = product.Id,
                    CategoryId = category.Id,
                    DisplayOrder = 1
                });
            }

            var attributeMappings = await _productAttributeService.GetProductAttributeMappingsByProductIdAsync(product.Id);
            var sizeMapping = attributeMappings.FirstOrDefault(mapping => mapping.ProductAttributeId == sizeAttribute.Id);
            if (sizeMapping is null)
            {
                sizeMapping = new ProductAttributeMapping
                {
                    ProductId = product.Id,
                    ProductAttributeId = sizeAttribute.Id,
                    TextPrompt = "Numara",
                    IsRequired = true,
                    AttributeControlType = AttributeControlType.RadioList,
                    DisplayOrder = 1
                };
                await _productAttributeService.InsertProductAttributeMappingAsync(sizeMapping);
            }

            var sizeValues = await _productAttributeService.GetProductAttributeValuesAsync(sizeMapping.Id);
            foreach (var (size, index) in item.Sizes.Select((size, index) => (size, index)))
            {
                if (sizeValues.Any(value => string.Equals(value.Name, size, StringComparison.OrdinalIgnoreCase)))
                    continue;

                await _productAttributeService.InsertProductAttributeValueAsync(new ProductAttributeValue
                {
                    ProductAttributeMappingId = sizeMapping.Id,
                    AttributeValueType = AttributeValueType.Simple,
                    Name = size,
                    DisplayOrder = index + 1
                });
            }

            var pictures = await _productService.GetProductPicturesByProductIdAsync(product.Id);
            if (pictures.Count == 0)
            {
                var imagePath = _fileProvider.MapPath($"~{DYSHOESHomePictureHelper.PluginImagesBasePath}/{item.ImageFileName}");
                var imageBytes = await _fileProvider.ReadAllBytesAsync(imagePath);
                if (imageBytes.Length > 0)
                {
                    var picture = await _pictureService.InsertPictureAsync(imageBytes, "image/jpeg", item.ImageFileName,
                        item.Name, item.Name, validateBinary: false);
                    await _productService.InsertProductPictureAsync(new ProductPicture
                    {
                        ProductId = product.Id,
                        PictureId = picture.Id,
                        DisplayOrder = 1
                    });
                }
            }
        }

        var settings = await _settingService.LoadSettingAsync<DYSHOESHomeSettings>();
        var sections = DYSHOESHomeContentHelper.DeserializeProductSections(settings.ProductSectionsJson);
        var order = sections.Count == 0 ? 1 : sections.Max(section => section.DisplayOrder) + 1;
        foreach (var item in products)
        {
            var category = categoryMap[item.CategoryName];
            var section = sectionCategories[item.Sku];
            if (sections.Any(existing => existing.ProductSource == "Category"
                && (string.Equals(existing.CategorySlug, section.Slug, StringComparison.OrdinalIgnoreCase)
                    || string.Equals(existing.CategoryName, category.Name, StringComparison.OrdinalIgnoreCase))))
                continue;

            sections.Add(new ProductSectionConfig
            {
                Show = true,
                Title = section.Title,
                Eyebrow = "Elile Shoes",
                ProductSource = "Category",
                CategoryId = category.Id,
                CategorySlug = section.Slug,
                CategoryName = category.Name,
                ProductCount = 8,
                SlidesPerView = 5,
                ViewAllUrl = section.ViewAllUrl,
                ViewAllText = "Tümünü gör",
                DisplayOrder = order++
            });
        }

        settings.ProductSectionsJson = JsonSerializer.Serialize(sections);
        await _settingService.SaveSettingAsync(settings);
    }

    protected async Task SeedCatalogProductsWhenCatalogIsEmptyAsync()
    {
        var existingProducts = await _productService.SearchProductsAsync(
            pageSize: 1,
            showHidden: true,
            overridePublished: true);

        if (existingProducts.TotalCount == 0)
            await SeedCatalogProductsAsync();
    }

    private sealed record SeedProduct(
        string Sku,
        string Name,
        string CategoryName,
        string ImageFileName,
        decimal Price,
        decimal OldPrice,
        string Description,
        string Slug,
        string[] Sizes);

    protected static DYSHOESHomeSettings CreateDefaultSettings()
    {
        var collections = new List<ContentCard>
        {
            new() { Title = "Kadın", Subtitle = "Yeni sezon", LinkUrl = "/kadin", DisplayOrder = 1, ImagePath = $"{DYSHOESHomePictureHelper.PluginImagesBasePath}/collection-women.svg" },
            new() { Title = "Erkek", Subtitle = "Günlük & spor", LinkUrl = "/erkek", DisplayOrder = 2, ImagePath = $"{DYSHOESHomePictureHelper.PluginImagesBasePath}/collection-men.svg" },
            new() { Title = "Çocuk", Subtitle = "Rahat adımlar", LinkUrl = "/cocuk", DisplayOrder = 3, ImagePath = $"{DYSHOESHomePictureHelper.PluginImagesBasePath}/collection-kids.svg" },
            new() { Title = "Outlet", Subtitle = "Fırsatlar", LinkUrl = "/outlet", DisplayOrder = 4, ImagePath = $"{DYSHOESHomePictureHelper.PluginImagesBasePath}/collection-outlet.svg" }
        };

        var promos = new List<ContentCard>
        {
            new() { Title = "Yeni sezon", Subtitle = "İlkbahar / yaz koleksiyonu", ButtonText = "Keşfet", LinkUrl = "/yeni", DisplayOrder = 1, ImagePath = $"{DYSHOESHomePictureHelper.PluginImagesBasePath}/promo-season.svg" },
            new() { Title = "Spor çizgi", Subtitle = "Koşu ve antrenman", ButtonText = "İncele", LinkUrl = "/spor", DisplayOrder = 2, ImagePath = $"{DYSHOESHomePictureHelper.PluginImagesBasePath}/promo-sport.svg" }
        };

        var features = new List<ContentCard>
        {
            new() { Title = "Ücretsiz kargo", Text = "Belirli tutarın üzerinde Türkiye geneli", DisplayOrder = 1 },
            new() { Title = "Kolay iade", Text = "14 gün içinde koşulsuz iade", DisplayOrder = 2 },
            new() { Title = "Orijinal ürün", Text = "Yetkili satıcı güvencesi", DisplayOrder = 3 },
            new() { Title = "Güvenli ödeme", Text = "3D Secure ile ödeme", DisplayOrder = 4 }
        };

        var heroBanners = new List<ContentCard>
        {
            new() { Title = "NEW NOW", Subtitle = "AUTUMN/WINTER", LinkUrl = "/yeni", DisplayOrder = 1, ImagePath = $"{DYSHOESHomePictureHelper.PluginImagesBasePath}/hero-DYSHOES.svg" },
            new() { Title = "YENİ SEZON", Subtitle = "İLKBAHAR / YAZ", LinkUrl = "/kadin", DisplayOrder = 2, ImagePath = $"{DYSHOESHomePictureHelper.PluginImagesBasePath}/promo-season.svg" },
            new() { Title = "SPOR ÇİZGİ", Subtitle = "KOŞU & ANTRENMAN", LinkUrl = "/spor", DisplayOrder = 3, ImagePath = $"{DYSHOESHomePictureHelper.PluginImagesBasePath}/promo-sport.svg" }
        };

        var productSections = new List<ProductSectionConfig>
        {
            new() { Show = true, Title = "Bu ürünleri senin için seçtik", Eyebrow = string.Empty, ProductSource = "Homepage", ProductCount = 24, SlidesPerView = 6, ViewAllUrl = "/kadin", ViewAllText = "Tümünü gör", DisplayOrder = 1 },
            new() { Show = true, Title = "Elile Shoes - Çok Satanlar", Eyebrow = "En çok sipariş edilenler", ProductSource = "BestSellers", ProductCount = 20, SlidesPerView = 5, ViewAllUrl = "/kadin", ViewAllText = "Tümünü gör", DisplayOrder = 2 },
            new() { Show = true, Title = "Öne Çıkan Tasarımlar", Eyebrow = string.Empty, ProductSource = "Category", CategoryId = 11, CategorySlug = "kadin", CategoryName = "Kadın", ProductCount = 20, SlidesPerView = 5, ViewAllUrl = "/kadin", ViewAllText = "Tümünü gör", DisplayOrder = 3 },
            new() { Show = true, Title = "Elile Shoes - Yeni Eklenen Modeller", Eyebrow = string.Empty, ProductSource = "Newest", ProductCount = 20, SlidesPerView = 5, ViewAllUrl = "/kadin", ViewAllText = "Tümünü gör", DisplayOrder = 4 },
            new() { Show = true, Title = "Sezon Finali - Zarif ve Güçlü - Topuklu Ayakkabı", Eyebrow = string.Empty, ProductSource = "Category", CategoryId = 2, CategorySlug = "topuklu", CategoryName = "Topuklu Ayakkabı", ProductCount = 20, SlidesPerView = 5, ViewAllUrl = "/topuklu", ViewAllText = "Tümünü gör", DisplayOrder = 5 },
            new() { Show = true, Title = "Sezon Finali - Doğal Dokular, Stil Sahibi Terlikler", Eyebrow = string.Empty, ProductSource = "Category", CategorySlug = "terlik", CategoryName = "Terlik", ProductCount = 20, SlidesPerView = 5, ViewAllUrl = "/terlik", ViewAllText = "Tümünü gör", DisplayOrder = 6 },
            new() { Show = true, Title = "Sezon Finali - Yazın Favorileri - Yeni Sandalet Modelleri", Eyebrow = string.Empty, ProductSource = "Category", CategorySlug = "sandalet", CategoryName = "Sandalet", ProductCount = 20, SlidesPerView = 5, ViewAllUrl = "/sandalet", ViewAllText = "Tümünü gör", DisplayOrder = 7 },
            DYSHOESHomeContentHelper.CreateLoaferSection(8)
        };

        var img = DYSHOESHomePictureHelper.PluginImagesBasePath;
        var categoryTiles = new List<ContentCard>
        {
            new() { Title = "Topuklu", LinkUrl = "/topuklu", DisplayOrder = 1, ImagePath = $"{img}/tile-topuklu.png" },
            new() { Title = "Babet", LinkUrl = "/babet", DisplayOrder = 2, ImagePath = $"{img}/tile-babet.png" },
            new() { Title = "Loafer", LinkUrl = "/loafer", DisplayOrder = 3, ImagePath = $"{img}/tile-loafer.png" },
            new() { Title = "Sandalet", LinkUrl = "/sandalet", DisplayOrder = 4, ImagePath = $"{img}/tile-sandalet.png" },
            new() { Title = "Terlik", LinkUrl = "/terlik", DisplayOrder = 5, ImagePath = $"{img}/tile-terlik.png" },
            new() { Title = "Sneakers", LinkUrl = "/sneakers", DisplayOrder = 6, ImagePath = $"{img}/tile-sneakers.png" },
            new() { Title = "Çanta", LinkUrl = "/canta", DisplayOrder = 7, ImagePath = $"{img}/tile-canta.png" }
        };

        var wideBanners = new List<ContentCard>
        {
            new() { Title = "Elile Shoes", Subtitle = "Yeni sezonun deri modellerini keşfedin.", ButtonText = string.Empty, LinkUrl = "/loafer", DisplayOrder = 1, InsertAfterIndex = 3, ImagePath = $"{DYSHOESHomePictureHelper.PluginImagesBasePath}/banner-wide.jpg" }
        };

        var categoryBanners = new List<ContentCard>
        {
            new() { Title = "Bot", Text = "Günün her adımında konfor.", LinkUrl = "/bot-cizme", DisplayOrder = 1, ImagePath = $"{DYSHOESHomePictureHelper.PluginImagesBasePath}/cat-bot.jpg" },
            new() { Title = "Günlük Ayakkabı", Text = "Şehir hayatına eşlik edenler.", LinkUrl = "/sneaker", DisplayOrder = 2, ImagePath = $"{DYSHOESHomePictureHelper.PluginImagesBasePath}/cat-gunluk.jpg" },
            new() { Title = "Topuklu Ayakkabı", Text = "Zarif adımların yeni hali.", LinkUrl = "/topuklu", DisplayOrder = 3, ImagePath = $"{DYSHOESHomePictureHelper.PluginImagesBasePath}/cat-topuklu.jpg" },
            new() { Title = "Sandalet", Text = "Yazın hafif ve özgür hali.", LinkUrl = "/sandalet", DisplayOrder = 4, ImagePath = $"{DYSHOESHomePictureHelper.PluginImagesBasePath}/cat-sandalet.jpg" }
        };

        return new DYSHOESHomeSettings
        {
            ShowAnnouncement = true,
            AnnouncementText = "SEÇİLİ MODELLERDE %30'A VARAN İNDİRİM BAŞLADI|TÜM SİPARİŞLERDE KARGO ÜCRETSİZ|VADE FARKSIZ TAKSİT İMKANI",
            AnnouncementLinkUrl = string.Empty,
            AnnouncementBackgroundColor = "#f3f3f3",
            AnnouncementTextColor = "#111111",
            AnnouncementSpeedSeconds = 28,
            ShowCollections = true,
            CollectionsTitle = "Koleksiyonlar",
            CollectionsJson = JsonSerializer.Serialize(collections),
            ShowPromoBanners = true,
            PromoBannersJson = JsonSerializer.Serialize(promos),
            ShowFeatures = true,
            FeaturesTitle = "Neden Elile Shoes?",
            FeaturesJson = JsonSerializer.Serialize(features),
            ShowProductsHeading = true,
            ProductsTitle = "Öne çıkanlar",
            ProductsSubtitle = "Sezonun en çok tercih edilen modelleri",
            ShowNewModelsCarousel = true,
            NewModelsTitle = "Yeni Eklenen Modeller",
            NewModelsEyebrow = "Yeni gelenler",
            NewModelsViewAllText = "Tümünü gör",
            NewModelsCategoryName = "Yeni Eklenen Modeller",
            NewModelsCategorySlug = "yeni-eklenen-modeller",
            ShowAboutTeaser = true,
            AboutTitle = "Hakkımızda",
            AboutText = "Elile Shoes olarak ayakkabıyı yalnızca bir ürün değil, yürüdüğünüz her adımın parçası olarak görüyoruz.",
            AboutButtonText = "Hikayemiz",
            AboutButtonUrl = "/about-us",
            ShowContactTeaser = true,
            ContactTitle = "İletişim",
            ContactText = "Sipariş, beden veya mağaza sorularınız için bize yazın.",
            ContactButtonText = "İletişime geç",
            ContactButtonUrl = "/contactus",
            UseDYSHOESHomepageLayout = true,
            ShowHeroBanners = true,
            HeroBannersJson = JsonSerializer.Serialize(heroBanners),
            HeroSliderAutoplay = true,
            HeroSliderDelayMs = 5000,
            HeroSliderLoop = true,
            HeroSliderPagination = true,
            ProductSectionsJson = JsonSerializer.Serialize(productSections),
            ShowCategoryTiles = true,
            CategoryTilesJson = JsonSerializer.Serialize(categoryTiles),
            WideBannersJson = JsonSerializer.Serialize(wideBanners),
            ShowCategoryBanners = true,
            CategoryBannersJson = JsonSerializer.Serialize(categoryBanners),
            CategoryBannersInsertAfterIndex = 5,
            ShowNewsletter = true,
            NewsletterTitle = "BÜLTENİMİZE ÜYE OLUN",
            NewsletterText = "Kampanyalardan ve yeni ürünlerden haberdar olmak için e-posta adresinizi bırakın. Abone olarak gizlilik politikasını kabul etmiş olursunuz."
        };
    }
}


