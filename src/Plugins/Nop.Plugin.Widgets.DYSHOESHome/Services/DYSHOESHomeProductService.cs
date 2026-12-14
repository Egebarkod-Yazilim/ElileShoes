using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.Mvc.Routing;
using Nop.Core;
using Nop.Core.Domain.Catalog;
using Nop.Plugin.Widgets.DYSHOESHome.Domain;
using Nop.Plugin.Widgets.DYSHOESHome.Models;
using Nop.Services.Catalog;
using Nop.Services.Orders;
using Nop.Services.Security;
using Nop.Services.Seo;
using Nop.Services.Stores;
using Nop.Web.Factories;
using Nop.Web.Framework.Mvc.Routing;
using Nop.Web.Models.Catalog;

namespace Nop.Plugin.Widgets.DYSHOESHome.Services;

public class DYSHOESHomeProductService : IDYSHOESHomeProductService
{
    protected readonly IAclService _aclService;
    protected readonly ICategoryService _categoryService;
    protected readonly IOrderReportService _orderReportService;
    protected readonly IProductModelFactory _productModelFactory;
    protected readonly IProductService _productService;
    protected readonly IStoreContext _storeContext;
    protected readonly IStoreMappingService _storeMappingService;
    protected readonly IUrlHelperFactory _urlHelperFactory;
    protected readonly IActionContextAccessor _actionContextAccessor;
    protected readonly IUrlRecordService _urlRecordService;

    public DYSHOESHomeProductService(
        IAclService aclService,
        ICategoryService categoryService,
        IOrderReportService orderReportService,
        IProductModelFactory productModelFactory,
        IProductService productService,
        IStoreContext storeContext,
        IStoreMappingService storeMappingService,
        IUrlHelperFactory urlHelperFactory,
        IActionContextAccessor actionContextAccessor,
        IUrlRecordService urlRecordService)
    {
        _aclService = aclService;
        _categoryService = categoryService;
        _orderReportService = orderReportService;
        _productModelFactory = productModelFactory;
        _productService = productService;
        _storeContext = storeContext;
        _storeMappingService = storeMappingService;
        _urlHelperFactory = urlHelperFactory;
        _actionContextAccessor = actionContextAccessor;
        _urlRecordService = urlRecordService;
    }

    public async Task<IList<ProductOverviewModel>> GetProductsAsync(ProductSectionConfig section)
    {
        if (section is null || !section.Show)
            return [];

        var pageSize = section.ProductCount > 0 ? section.ProductCount : 20;
        var store = await _storeContext.GetCurrentStoreAsync();
        var source = (section.ProductSource ?? "BestSellers").Trim();

        IList<Product> products;

        switch (source)
        {
            case "Selected":
            {
                var ids = (section.ProductIds ?? []).Where(id => id > 0).Distinct().Take(100).ToList();
                var selected = (await _productService.GetProductsByIdsAsync(ids.ToArray())).ToDictionary(p => p.Id);
                products = ids.Where(selected.ContainsKey).Select(id => selected[id]).ToList();
                break;
            }
            case "Category":
            {
                var categoryId = await ResolveCategoryIdAsync(section);
                if (categoryId <= 0)
                    return [];

                products = await _productService.SearchProductsAsync(
                    pageSize: pageSize,
                    categoryIds: new List<int> { categoryId },
                    storeId: store.Id,
                    visibleIndividuallyOnly: true,
                    orderBy: ProductSortingEnum.CreatedOn);
                break;
            }
            case "Homepage":
                products = await _productService.GetAllProductsDisplayedOnHomepageAsync();
                products = products.Take(pageSize).ToList();
                break;
            case "Newest":
            {
                var categoryId = await ResolveCategoryIdAsync(section);
                products = await _productService.SearchProductsAsync(
                    pageSize: pageSize,
                    categoryIds: categoryId > 0 ? new List<int> { categoryId } : null,
                    storeId: store.Id,
                    visibleIndividuallyOnly: true,
                    orderBy: ProductSortingEnum.CreatedOn);
                break;
            }
            default:
            {
                var report = await (await _orderReportService.BestSellersReportAsync(
                    storeId: store.Id,
                    pageSize: pageSize)).ToListAsync();

                products = await _productService.GetProductsByIdsAsync(report.Select(x => x.ProductId).ToArray());
                break;
            }
        }

        var available = new List<Product>();
        foreach (var product in products)
        {
            if (product.Deleted || !product.Published)
                continue;
            if (!await _aclService.AuthorizeAsync(product) || !await _storeMappingService.AuthorizeAsync(product))
                continue;
            if (!_productService.ProductIsAvailable(product) || !product.VisibleIndividually)
                continue;
            available.Add(product);
            if (available.Count >= pageSize)
                break;
        }

        if (!available.Any())
            return [];

        return (await _productModelFactory.PrepareProductOverviewModelsAsync(available, true, true)).ToList();
    }

    public async Task<DYSHOESProductCarouselModel> BuildCarouselAsync(ProductSectionConfig section, int sectionIndex)
    {
        var products = await GetProductsAsync(section);
        if (!products.Any())
            return null;

        var viewAllUrl = section.ViewAllUrl?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(viewAllUrl) &&
            string.Equals(section.ProductSource, "Category", StringComparison.OrdinalIgnoreCase))
        {
            var categoryId = await ResolveCategoryIdAsync(section);
            if (categoryId > 0)
            {
                var category = await _categoryService.GetCategoryByIdAsync(categoryId);
                if (category is not null)
                {
                    var seName = await _urlRecordService.GetSeNameAsync(category, 0, true, ensureTwoPublishedLanguages: false);
                    var urlHelper = _urlHelperFactory.GetUrlHelper(_actionContextAccessor.ActionContext);
                    viewAllUrl = urlHelper.RouteUrl(NopRoutingDefaults.RouteName.Generic.Category, new { SeName = seName }) ?? $"/{seName}";
                }
            }
        }

        return new DYSHOESProductCarouselModel
        {
            TitleId = $"DYSHOES-section-{sectionIndex}-title",
            Eyebrow = string.IsNullOrWhiteSpace(section.Eyebrow) ? "Elile Shoes" : section.Eyebrow,
            Title = section.Title ?? string.Empty,
            ViewAllUrl = viewAllUrl,
            ViewAllText = string.IsNullOrWhiteSpace(section.ViewAllText) ? "Tümünü gör" : section.ViewAllText,
            SlidesPerView = section.SlidesPerView > 0 ? section.SlidesPerView : 5,
            Products = products
        };
    }

    protected async Task<int> ResolveCategoryIdAsync(ProductSectionConfig section)
    {
        if (section.CategoryId > 0)
        {
            var byId = await _categoryService.GetCategoryByIdAsync(section.CategoryId);
            if (byId is not null && !byId.Deleted)
                return byId.Id;
        }

        var slug = (section.CategorySlug ?? string.Empty).Trim().TrimStart('/');
        if (!string.IsNullOrWhiteSpace(slug))
        {
            var fromSlug = await ResolveCategoryIdBySlugAsync(slug);
            if (fromSlug > 0)
                return fromSlug;

            if (string.Equals(slug, "loafer", StringComparison.OrdinalIgnoreCase))
            {
                fromSlug = await ResolveCategoryIdBySlugAsync("loafer-babet");
                if (fromSlug > 0)
                    return fromSlug;
            }
        }

        var name = (section.CategoryName ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(name))
            return 0;

        var categories = await _categoryService.GetAllCategoriesAsync(showHidden: true);
        var match = categories.FirstOrDefault(c =>
            !c.Deleted && string.Equals(c.Name, name, StringComparison.OrdinalIgnoreCase));

        if (match is null && string.Equals(name, "Loafer", StringComparison.OrdinalIgnoreCase))
        {
            match = categories.FirstOrDefault(c =>
                !c.Deleted && c.Name.Contains("Loafer", StringComparison.OrdinalIgnoreCase));
        }

        return match?.Id ?? 0;
    }

    protected async Task<int> ResolveCategoryIdBySlugAsync(string slug)
    {
        var record = await _urlRecordService.GetBySlugAsync(slug);
        if (record is not null && record.IsActive &&
            string.Equals(record.EntityName, nameof(Category), StringComparison.OrdinalIgnoreCase))
            return record.EntityId;

        return 0;
    }
}


