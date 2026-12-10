using Nop.Web.Models.Catalog;

namespace Nop.Plugin.Widgets.DYSHOESHome.Models;

public class DYSHOESProductCarouselModel
{
    public string TitleId { get; set; } = "DYSHOES-carousel-title";

    public string Eyebrow { get; set; } = string.Empty;

    public string Title { get; set; } = string.Empty;

    public string ViewAllUrl { get; set; } = string.Empty;

    public string ViewAllText { get; set; } = "Tümünü gör";

    public int SlidesPerView { get; set; } = 5;

    public IList<ProductOverviewModel> Products { get; set; } = new List<ProductOverviewModel>();
}


