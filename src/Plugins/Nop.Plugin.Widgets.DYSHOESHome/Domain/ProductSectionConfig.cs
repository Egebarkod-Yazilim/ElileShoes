namespace Nop.Plugin.Widgets.DYSHOESHome.Domain;

/// <summary>
/// Admin-managed product carousel section for the DYSHOES-style homepage.
/// </summary>
public class ProductSectionConfig
{
    public bool Show { get; set; } = true;

    public string Title { get; set; } = string.Empty;

    public string Eyebrow { get; set; } = "Elile Shoes";

    /// <summary>
    /// BestSellers | Category | Homepage | Newest | Selected
    /// </summary>
    public string ProductSource { get; set; } = "BestSellers";

    public List<int> ProductIds { get; set; } = new();

    public int CategoryId { get; set; }

    public string CategorySlug { get; set; } = string.Empty;

    public string CategoryName { get; set; } = string.Empty;

    public int ProductCount { get; set; } = 20;

    /// <summary>
    /// Visible product cards per row on desktop (e.g. 5 or 6).
    /// </summary>
    public int SlidesPerView { get; set; } = 5;

    public string ViewAllUrl { get; set; } = string.Empty;

    public string ViewAllText { get; set; } = "Tümünü gör";

    public int DisplayOrder { get; set; }

    /// <summary>
    /// When true, the carousel is rendered immediately above the newsletter block.
    /// </summary>
    public bool PlaceBeforeNewsletter { get; set; }
}


