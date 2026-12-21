using LinqToDB;
using Nop.Core.Domain.Catalog;

namespace Nop.Services.Catalog;

public partial interface IProductService
{
    Task<IList<ProductAttributeValue>> GetCatalogVariantValuesAsync(IList<int> categoryIds, int storeId, bool colors);
}

public partial class ProductService
{
    public async Task<IList<ProductAttributeValue>> GetCatalogVariantValuesAsync(IList<int> categoryIds, int storeId, bool colors)
    {
        var products = _productRepository.Table.Where(p => p.Published && !p.Deleted && p.VisibleIndividually);
        products = await _storeMappingService.ApplyStoreMapping(products, storeId);
        products = await _aclService.ApplyAcl(products, await _workContext.GetCurrentCustomerAsync());
        if (categoryIds?.Count > 0)
            products = products.Where(p => _productCategoryRepository.Table.Any(c => c.ProductId == p.Id && categoryIds.Contains(c.CategoryId)));

        var query = from value in _shoeSizeValueRepository.Table
                    join mapping in _productAttributeMappingRepository.Table on value.ProductAttributeMappingId equals mapping.Id
                    join attribute in _shoeSizeAttributeRepository.Table on mapping.ProductAttributeId equals attribute.Id
                    join product in products on mapping.ProductId equals product.Id
                    let name = attribute.Name.ToLower()
                    where colors
                        ? (name.Contains("renk") || name.Contains("color") || name.Contains("colour"))
                          && !name.Contains("beden") && !name.Contains("numara") && !name.Contains("size") && !name.Contains("ebat")
                        : name.Contains("beden") || name.Contains("numara") || name.Contains("size") || name.Contains("ebat") || name.Contains("ölçü") || name.Contains("olcu")
                    select value;
        return await query.ToListAsync();
    }
}
