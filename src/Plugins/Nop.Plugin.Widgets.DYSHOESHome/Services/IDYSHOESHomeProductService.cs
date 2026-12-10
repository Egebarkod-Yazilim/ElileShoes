using Nop.Plugin.Widgets.DYSHOESHome.Domain;
using Nop.Plugin.Widgets.DYSHOESHome.Models;
using Nop.Web.Models.Catalog;

namespace Nop.Plugin.Widgets.DYSHOESHome.Services;

public interface IDYSHOESHomeProductService
{
    Task<IList<ProductOverviewModel>> GetProductsAsync(ProductSectionConfig section);

    Task<DYSHOESProductCarouselModel> BuildCarouselAsync(ProductSectionConfig section, int sectionIndex);
}

