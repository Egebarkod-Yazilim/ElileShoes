using Nop.Core.Configuration;

namespace Nop.Plugin.Widgets.DYSHOESHome;

/// <summary>
/// Admin-managed homepage content for the DYSHOES shoes storefront.
/// </summary>
public class DYSHOESHomeSettings : ISettings
{
    public bool ShowAnnouncement { get; set; } = true;

    public string AnnouncementText { get; set; } = "Ücretsiz kargo · Kolay iade · Güvenli ödeme";

    public string AnnouncementLinkUrl { get; set; } = string.Empty;

    public string AnnouncementBackgroundColor { get; set; } = "#14110f";

    public string AnnouncementTextColor { get; set; } = "#f3efe8";

    public string DrawerTabsJson { get; set; } = "[]";

    /// <summary>
    /// Full marquee cycle duration in seconds (lower = faster).
    /// </summary>
    public int AnnouncementSpeedSeconds { get; set; } = 32;

    public bool ShowCollections { get; set; } = true;

    public string CollectionsTitle { get; set; } = "Koleksiyonlar";

    public string CollectionsJson { get; set; } = "[]";

    public bool ShowPromoBanners { get; set; } = true;

    public string PromoBannersJson { get; set; } = "[]";

    public bool ShowFeatures { get; set; } = true;

    public string FeaturesTitle { get; set; } = "Neden DYSHOES?";

    public string FeaturesJson { get; set; } = "[]";

    public bool ShowProductsHeading { get; set; } = true;

    public string ProductsTitle { get; set; } = "Öne çıkanlar";

    public string ProductsSubtitle { get; set; } = "Sezonun en çok tercih edilen modelleri";

    public bool ShowNewModelsCarousel { get; set; } = true;

    public string NewModelsTitle { get; set; } = "Yeni Eklenen Modeller";

    public string NewModelsEyebrow { get; set; } = "Yeni gelenler";

    public string NewModelsViewAllText { get; set; } = "Tümünü gör";

    public int NewModelsCategoryId { get; set; }

    public string NewModelsCategoryName { get; set; } = "Yeni Eklenen Modeller";

    public string NewModelsCategorySlug { get; set; } = "yeni-eklenen-modeller";

    public bool ShowAboutTeaser { get; set; } = true;

    public string AboutTitle { get; set; } = "Hakkımızda";

    public string AboutText { get; set; } = string.Empty;

    public int AboutPictureId { get; set; }

    public string AboutButtonText { get; set; } = "Daha fazla";

    public string AboutButtonUrl { get; set; } = "/about-us";

    public bool ShowContactTeaser { get; set; } = true;

    public string ContactTitle { get; set; } = "İletişim";

    public string ContactText { get; set; } = string.Empty;

    public string ContactButtonText { get; set; } = "Bize yazın";

    public string ContactButtonUrl { get; set; } = "/contactus";

    public bool UseDYSHOESHomepageLayout { get; set; } = true;

    public bool ShowHeroBanners { get; set; } = true;

    public string HeroBannersJson { get; set; } = "[]";

    public bool HeroSliderAutoplay { get; set; } = true;

    public int HeroSliderDelayMs { get; set; } = 5000;

    public bool HeroSliderLoop { get; set; } = true;

    public bool HeroSliderPagination { get; set; } = true;

    public string ProductSectionsJson { get; set; } = "[]";

    public bool ShowCategoryTiles { get; set; } = true;

    public string CategoryTilesJson { get; set; } = "[]";

    public string ShoeSizesCsv { get; set; } = "36,37,38,39,40";

    public string WideBannersJson { get; set; } = "[]";

    public bool ShowCategoryBanners { get; set; } = true;

    public string CategoryBannersJson { get; set; } = "[]";

    /// <summary>
    /// Insert the 3-column category banners after this rendered product section index.
    /// </summary>
    public int CategoryBannersInsertAfterIndex { get; set; } = 5;

    public bool ShowNewsletter { get; set; } = true;

    public string NewsletterTitle { get; set; } = string.Empty;

    public string NewsletterText { get; set; } = string.Empty;
}


