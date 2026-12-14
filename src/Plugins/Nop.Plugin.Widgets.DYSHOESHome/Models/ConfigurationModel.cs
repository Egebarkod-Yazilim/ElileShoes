using System.ComponentModel.DataAnnotations;
using Nop.Web.Framework.Models;
using Nop.Web.Framework.Mvc.ModelBinding;

namespace Nop.Plugin.Widgets.DYSHOESHome.Models;

public record ConfigurationModel : BaseNopModel
{
    [NopResourceDisplayName("Plugins.Widgets.DYSHOESHome.ShowAnnouncement")]
    public bool ShowAnnouncement { get; set; }

    [NopResourceDisplayName("Plugins.Widgets.DYSHOESHome.AnnouncementText")]
    public string AnnouncementText { get; set; }

    [NopResourceDisplayName("Plugins.Widgets.DYSHOESHome.AnnouncementLinkUrl")]
    public string AnnouncementLinkUrl { get; set; }

    [NopResourceDisplayName("Plugins.Widgets.DYSHOESHome.AnnouncementBackgroundColor")]
    public string AnnouncementBackgroundColor { get; set; }

    [NopResourceDisplayName("Plugins.Widgets.DYSHOESHome.AnnouncementTextColor")]
    public string AnnouncementTextColor { get; set; }

    [NopResourceDisplayName("Plugins.Widgets.DYSHOESHome.AnnouncementSpeedSeconds")]
    public int AnnouncementSpeedSeconds { get; set; }

    public IList<ContentCardModel> DrawerTabs { get; set; } = new List<ContentCardModel>();

    [NopResourceDisplayName("Plugins.Widgets.DYSHOESHome.ShowCollections")]
    public bool ShowCollections { get; set; }

    [NopResourceDisplayName("Plugins.Widgets.DYSHOESHome.CollectionsTitle")]
    public string CollectionsTitle { get; set; }

    public IList<ContentCardModel> Collections { get; set; } = new List<ContentCardModel>();

    [NopResourceDisplayName("Plugins.Widgets.DYSHOESHome.ShowPromoBanners")]
    public bool ShowPromoBanners { get; set; }

    public IList<ContentCardModel> PromoBanners { get; set; } = new List<ContentCardModel>();

    [NopResourceDisplayName("Plugins.Widgets.DYSHOESHome.ShowFeatures")]
    public bool ShowFeatures { get; set; }

    [NopResourceDisplayName("Plugins.Widgets.DYSHOESHome.FeaturesTitle")]
    public string FeaturesTitle { get; set; }

    public IList<ContentCardModel> Features { get; set; } = new List<ContentCardModel>();

    [NopResourceDisplayName("Plugins.Widgets.DYSHOESHome.ShowProductsHeading")]
    public bool ShowProductsHeading { get; set; }

    [NopResourceDisplayName("Plugins.Widgets.DYSHOESHome.ProductsTitle")]
    public string ProductsTitle { get; set; }

    [NopResourceDisplayName("Plugins.Widgets.DYSHOESHome.ProductsSubtitle")]
    public string ProductsSubtitle { get; set; }

    [NopResourceDisplayName("Plugins.Widgets.DYSHOESHome.ShowAboutTeaser")]
    public bool ShowAboutTeaser { get; set; }

    [NopResourceDisplayName("Plugins.Widgets.DYSHOESHome.AboutTitle")]
    public string AboutTitle { get; set; }

    [NopResourceDisplayName("Plugins.Widgets.DYSHOESHome.AboutText")]
    public string AboutText { get; set; }

    [NopResourceDisplayName("Plugins.Widgets.DYSHOESHome.AboutPictureId")]
    [UIHint("Picture")]
    public int AboutPictureId { get; set; }

    [NopResourceDisplayName("Plugins.Widgets.DYSHOESHome.AboutButtonText")]
    public string AboutButtonText { get; set; }

    [NopResourceDisplayName("Plugins.Widgets.DYSHOESHome.AboutButtonUrl")]
    public string AboutButtonUrl { get; set; }

    [NopResourceDisplayName("Plugins.Widgets.DYSHOESHome.ShowContactTeaser")]
    public bool ShowContactTeaser { get; set; }

    [NopResourceDisplayName("Plugins.Widgets.DYSHOESHome.ContactTitle")]
    public string ContactTitle { get; set; }

    [NopResourceDisplayName("Plugins.Widgets.DYSHOESHome.ContactText")]
    public string ContactText { get; set; }

    [NopResourceDisplayName("Plugins.Widgets.DYSHOESHome.ContactButtonText")]
    public string ContactButtonText { get; set; }

    [NopResourceDisplayName("Plugins.Widgets.DYSHOESHome.ContactButtonUrl")]
    public string ContactButtonUrl { get; set; }

    [NopResourceDisplayName("Plugins.Widgets.DYSHOESHome.ShowNewModelsCarousel")]
    public bool ShowNewModelsCarousel { get; set; }

    [NopResourceDisplayName("Plugins.Widgets.DYSHOESHome.NewModelsTitle")]
    public string NewModelsTitle { get; set; }

    [NopResourceDisplayName("Plugins.Widgets.DYSHOESHome.NewModelsEyebrow")]
    public string NewModelsEyebrow { get; set; }

    [NopResourceDisplayName("Plugins.Widgets.DYSHOESHome.NewModelsViewAllText")]
    public string NewModelsViewAllText { get; set; }

    [NopResourceDisplayName("Plugins.Widgets.DYSHOESHome.NewModelsCategoryId")]
    public int NewModelsCategoryId { get; set; }

    [NopResourceDisplayName("Plugins.Widgets.DYSHOESHome.NewModelsCategoryName")]
    public string NewModelsCategoryName { get; set; }

    [NopResourceDisplayName("Plugins.Widgets.DYSHOESHome.NewModelsCategorySlug")]
    public string NewModelsCategorySlug { get; set; }

    [NopResourceDisplayName("Plugins.Widgets.DYSHOESHome.UseDYSHOESHomepageLayout")]
    public bool UseDYSHOESHomepageLayout { get; set; }

    [NopResourceDisplayName("Plugins.Widgets.DYSHOESHome.ShowHeroBanners")]
    public bool ShowHeroBanners { get; set; }

    public bool HeroSliderAutoplay { get; set; }

    public int HeroSliderDelayMs { get; set; }

    public bool HeroSliderLoop { get; set; }

    public bool HeroSliderPagination { get; set; }

    public IList<ContentCardModel> HeroBanners { get; set; } = new List<ContentCardModel>();

    public IList<ProductSectionConfigModel> ProductSections { get; set; } = new List<ProductSectionConfigModel>();

    [NopResourceDisplayName("Plugins.Widgets.DYSHOESHome.ShowCategoryTiles")]
    public bool ShowCategoryTiles { get; set; }

    public IList<ContentCardModel> CategoryTiles { get; set; } = new List<ContentCardModel>();

    public IList<string> ShoeSizes { get; set; } = new List<string> { "36", "37", "38", "39", "40" };

    public IList<ContentCardModel> WideBanners { get; set; } = new List<ContentCardModel>();

    [NopResourceDisplayName("Plugins.Widgets.DYSHOESHome.ShowCategoryBanners")]
    public bool ShowCategoryBanners { get; set; }

    [NopResourceDisplayName("Plugins.Widgets.DYSHOESHome.CategoryBannersInsertAfterIndex")]
    public int CategoryBannersInsertAfterIndex { get; set; } = 5;

    public IList<ContentCardModel> CategoryBanners { get; set; } = new List<ContentCardModel>();

    [NopResourceDisplayName("Plugins.Widgets.DYSHOESHome.ShowNewsletter")]
    public bool ShowNewsletter { get; set; }

    [NopResourceDisplayName("Plugins.Widgets.DYSHOESHome.NewsletterTitle")]
    public string NewsletterTitle { get; set; }

    [NopResourceDisplayName("Plugins.Widgets.DYSHOESHome.NewsletterText")]
    public string NewsletterText { get; set; }
}

public record ContentCardModel : BaseNopModel
{
    [UIHint("Picture")]
    public int MobilePictureId { get; set; }

    [NopResourceDisplayName("Plugins.Widgets.DYSHOESHome.Card.PictureId")]
    [UIHint("Picture")]
    public int PictureId { get; set; }

    [NopResourceDisplayName("Plugins.Widgets.DYSHOESHome.Card.ImagePath")]
    public string ImagePath { get; set; }

    [NopResourceDisplayName("Plugins.Widgets.DYSHOESHome.Card.VideoDownloadId")]
    [UIHint("Download")]
    public int VideoDownloadId { get; set; }

    [NopResourceDisplayName("Plugins.Widgets.DYSHOESHome.Card.Title")]
    public string Title { get; set; }

    [NopResourceDisplayName("Plugins.Widgets.DYSHOESHome.Card.Subtitle")]
    public string Subtitle { get; set; }

    [NopResourceDisplayName("Plugins.Widgets.DYSHOESHome.Card.Text")]
    public string Text { get; set; }

    [NopResourceDisplayName("Plugins.Widgets.DYSHOESHome.Card.LinkUrl")]
    public string LinkUrl { get; set; }

    [NopResourceDisplayName("Plugins.Widgets.DYSHOESHome.Card.ButtonText")]
    public string ButtonText { get; set; }

    [NopResourceDisplayName("Plugins.Widgets.DYSHOESHome.Card.IsPublished")]
    public bool IsPublished { get; set; } = true;

    [NopResourceDisplayName("Plugins.Widgets.DYSHOESHome.Card.DisplayOrder")]
    public int DisplayOrder { get; set; }

    [NopResourceDisplayName("Plugins.Widgets.DYSHOESHome.Card.InsertAfterIndex")]
    public int InsertAfterIndex { get; set; } = -1;
}

public record ProductSectionConfigModel : BaseNopModel
{
    public string ProductIdsCsv { get; set; } = string.Empty;

    public IList<SelectedCarouselProductModel> SelectedProducts { get; set; } = new List<SelectedCarouselProductModel>();

    [NopResourceDisplayName("Plugins.Widgets.DYSHOESHome.ProductSection.Show")]
    public bool Show { get; set; }

    [NopResourceDisplayName("Plugins.Widgets.DYSHOESHome.ProductSection.Title")]
    public string Title { get; set; }

    [NopResourceDisplayName("Plugins.Widgets.DYSHOESHome.ProductSection.Eyebrow")]
    public string Eyebrow { get; set; } = "Elile Shoes";

    [NopResourceDisplayName("Plugins.Widgets.DYSHOESHome.ProductSection.ProductSource")]
    public string ProductSource { get; set; } = "BestSellers";

    [NopResourceDisplayName("Plugins.Widgets.DYSHOESHome.ProductSection.CategoryId")]
    public int CategoryId { get; set; }

    [NopResourceDisplayName("Plugins.Widgets.DYSHOESHome.ProductSection.CategorySlug")]
    public string CategorySlug { get; set; }

    [NopResourceDisplayName("Plugins.Widgets.DYSHOESHome.ProductSection.CategoryName")]
    public string CategoryName { get; set; }

    [NopResourceDisplayName("Plugins.Widgets.DYSHOESHome.ProductSection.ProductCount")]
    public int ProductCount { get; set; } = 20;

    [NopResourceDisplayName("Plugins.Widgets.DYSHOESHome.ProductSection.SlidesPerView")]
    public int SlidesPerView { get; set; } = 5;

    [NopResourceDisplayName("Plugins.Widgets.DYSHOESHome.ProductSection.ViewAllUrl")]
    public string ViewAllUrl { get; set; }

    [NopResourceDisplayName("Plugins.Widgets.DYSHOESHome.ProductSection.ViewAllText")]
    public string ViewAllText { get; set; } = "Tümünü gör";

    [NopResourceDisplayName("Plugins.Widgets.DYSHOESHome.ProductSection.DisplayOrder")]
    public int DisplayOrder { get; set; }

    [NopResourceDisplayName("Plugins.Widgets.DYSHOESHome.ProductSection.PlaceBeforeNewsletter")]
    public bool PlaceBeforeNewsletter { get; set; }
}

public record SelectedCarouselProductModel
{
    public int Id { get; set; }
    public string Name { get; set; }
    public string Sku { get; set; }
}


