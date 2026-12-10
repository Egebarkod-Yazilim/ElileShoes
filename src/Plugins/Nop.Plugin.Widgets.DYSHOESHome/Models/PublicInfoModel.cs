using Nop.Web.Framework.Models;

namespace Nop.Plugin.Widgets.DYSHOESHome.Models;

public record PublicInfoModel : BaseNopModel
{
    public string WidgetZone { get; set; }

    public bool ShowAnnouncement { get; set; }

    public string AnnouncementText { get; set; }

    public string AnnouncementLinkUrl { get; set; }

    public string AnnouncementBackgroundColor { get; set; }

    public string AnnouncementTextColor { get; set; }

    public int AnnouncementSpeedSeconds { get; set; }

    public bool ShowCollections { get; set; }

    public string CollectionsTitle { get; set; }

    public IList<PublicCardModel> Collections { get; set; } = new List<PublicCardModel>();

    public bool ShowPromoBanners { get; set; }

    public IList<PublicCardModel> PromoBanners { get; set; } = new List<PublicCardModel>();

    public bool ShowFeatures { get; set; }

    public string FeaturesTitle { get; set; }

    public IList<PublicCardModel> Features { get; set; } = new List<PublicCardModel>();

    public bool ShowProductsHeading { get; set; }

    public string ProductsTitle { get; set; }

    public string ProductsSubtitle { get; set; }

    public bool ShowAboutTeaser { get; set; }

    public string AboutTitle { get; set; }

    public string AboutText { get; set; }

    public string AboutPictureUrl { get; set; }

    public string AboutButtonText { get; set; }

    public string AboutButtonUrl { get; set; }

    public bool ShowContactTeaser { get; set; }

    public string ContactTitle { get; set; }

    public string ContactText { get; set; }

    public string ContactButtonText { get; set; }

    public string ContactButtonUrl { get; set; }
}

public record PublicCardModel : BaseNopModel
{
    public string MobilePictureUrl { get; set; } = string.Empty;

    public string PictureUrl { get; set; }

    public string VideoUrl { get; set; }

    public string Title { get; set; }

    public string Subtitle { get; set; }

    public string Text { get; set; }

    public string LinkUrl { get; set; }

    public string ButtonText { get; set; }
}

