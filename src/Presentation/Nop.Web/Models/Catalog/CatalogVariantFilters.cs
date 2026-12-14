using Microsoft.AspNetCore.Mvc.Rendering;

namespace Nop.Web.Models.Catalog;

public partial record CatalogProductsCommand
{
    public List<string> Sizes { get; set; } = new();
    public List<string> Colors { get; set; } = new();
}

public partial record CatalogProductsModel
{
    public IList<SelectListItem> SizeFilters { get; set; } = new List<SelectListItem>();
    public IList<SelectListItem> ColorFilters { get; set; } = new List<SelectListItem>();
}
