namespace Nop.Plugin.Widgets.DYSHOESHome.Models;

public class HomepageViewModel
{
    public IList<string> ShoeSizes { get; set; } = new List<string>();
    public bool UseDYSHOESLayout { get; set; }

    public bool ShowHeroBanners { get; set; }

    public IList<PublicCardModel> HeroBanners { get; set; } = new List<PublicCardModel>();

    public bool HeroSliderAutoplay { get; set; } = true;

    public int HeroSliderDelayMs { get; set; } = 5000;

    public bool HeroSliderLoop { get; set; } = true;

    public bool HeroSliderPagination { get; set; } = true;

    public IList<HomepageProductSectionModel> ProductSections { get; set; } = new List<HomepageProductSectionModel>();

    public bool ShowCategoryTiles { get; set; }

    public IList<PublicCardModel> CategoryTiles { get; set; } = new List<PublicCardModel>();

    public IList<WideBannerModel> WideBanners { get; set; } = new List<WideBannerModel>();

    public bool ShowCategoryBanners { get; set; }

    public int CategoryBannersInsertAfterIndex { get; set; } = 5;

    public IList<PublicCardModel> CategoryBanners { get; set; } = new List<PublicCardModel>();

    public bool ShowNewsletter { get; set; }

    public string NewsletterTitle { get; set; } = string.Empty;

    public string NewsletterText { get; set; } = string.Empty;

    public string StoreName { get; set; } = string.Empty;
}

public class HomepageProductSectionModel
{
    public int SectionIndex { get; set; }

    public bool PlaceBeforeNewsletter { get; set; }

    public DYSHOESProductCarouselModel Carousel { get; set; }
}

public record WideBannerModel : PublicCardModel
{
    public int InsertAfterIndex { get; set; } = -1;
}

