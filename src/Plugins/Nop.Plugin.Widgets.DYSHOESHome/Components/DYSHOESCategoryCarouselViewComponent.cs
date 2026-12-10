using Microsoft.AspNetCore.Mvc;
using Nop.Core;
using Nop.Core.Domain.Catalog;
using Nop.Plugin.Widgets.DYSHOESHome.Models;
using Nop.Services.Catalog;
using Nop.Services.Configuration;
using Nop.Services.Security;
using Nop.Services.Seo;
using Nop.Services.Stores;
using Nop.Web.Factories;
using Nop.Web.Framework.Components;
using Nop.Web.Framework.Mvc.Routing;

namespace Nop.Plugin.Widgets.DYSHOESHome.Components;

public class DYSHOESCategoryCarouselViewComponent : NopViewComponent
{
    protected readonly IAclService _aclService;
    protected readonly ICategoryService _categoryService;
    protected readonly IProductModelFactory _productModelFactory;
    protected readonly IProductService _productService;
    protected readonly ISettingService _settingService;
    protected readonly IStoreContext _storeContext;
    protected readonly IStoreMappingService _storeMappingService;
    protected readonly IUrlRecordService _urlRecordService;

    public DYSHOESCategoryCarouselViewComponent(
        IAclService aclService,
        ICategoryService categoryService,
        IProductModelFactory productModelFactory,
        IProductService productService,
        ISettingService settingService,
        IStoreContext storeContext,
        IStoreMappingService storeMappingService,
        IUrlRecordService urlRecordService)
    {
        _aclService = aclService;
        _categoryService = categoryService;
        _productModelFactory = productModelFactory;
        _productService = productService;
        _settingService = settingService;
        _storeContext = storeContext;
        _storeMappingService = storeMappingService;
        _urlRecordService = urlRecordService;
    }

    public async Task<IViewComponentResult> InvokeAsync()
    {
        var settings = await _settingService.LoadSettingAsync<DYSHOESHomeSettings>();
        if (!settings.ShowNewModelsCarousel)
            return Content(string.Empty);

        var categoryId = await ResolveCategoryIdAsync(settings);
        if (categoryId <= 0)
            return Content(string.Empty);

        var store = await _storeContext.GetCurrentStoreAsync();
        var products = await _productService.SearchProductsAsync(
            pageSize: 24,
            categoryIds: new List<int> { categoryId },
            storeId: store.Id,
            visibleIndividuallyOnly: true,
            orderBy: ProductSortingEnum.CreatedOn);

        var available = new List<Product>();
        foreach (var product in products)
        {
            if (!await _aclService.AuthorizeAsync(product) || !await _storeMappingService.AuthorizeAsync(product))
                continue;
            if (!_productService.ProductIsAvailable(product) || !product.VisibleIndividually)
                continue;
            available.Add(product);
        }

        if (!available.Any())
            return Content(string.Empty);

        var category = await _categoryService.GetCategoryByIdAsync(categoryId);
        if (category is null)
            return Content(string.Empty);

        var seName = await _urlRecordService.GetSeNameAsync(category, 0, true, ensureTwoPublishedLanguages: false);
        var items = (await _productModelFactory.PrepareProductOverviewModelsAsync(available, true, true)).ToList();

        var model = new DYSHOESProductCarouselModel
        {
            TitleId = "DYSHOES-new-models-title",
            Eyebrow = string.IsNullOrWhiteSpace(settings.NewModelsEyebrow) ? "Yeni gelenler" : settings.NewModelsEyebrow,
            Title = string.IsNullOrWhiteSpace(settings.NewModelsTitle) ? "Yeni Eklenen Modeller" : settings.NewModelsTitle,
            ViewAllUrl = Url.RouteUrl(NopRoutingDefaults.RouteName.Generic.Category, new { SeName = seName }) ?? $"/{seName}",
            ViewAllText = string.IsNullOrWhiteSpace(settings.NewModelsViewAllText) ? "Tümünü gör" : settings.NewModelsViewAllText,
            Products = items
        };

        return View("~/Plugins/Widgets.DYSHOESHome/Views/CategoryCarousel.cshtml", model);
    }

    protected async Task<int> ResolveCategoryIdAsync(DYSHOESHomeSettings settings)
    {
        if (settings.NewModelsCategoryId > 0)
        {
            var byId = await _categoryService.GetCategoryByIdAsync(settings.NewModelsCategoryId);
            if (byId is not null && !byId.Deleted)
                return byId.Id;
        }

        var slug = (settings.NewModelsCategorySlug ?? string.Empty).Trim().TrimStart('/');
        if (!string.IsNullOrWhiteSpace(slug))
        {
            var record = await _urlRecordService.GetBySlugAsync(slug);
            if (record is not null && record.IsActive &&
                string.Equals(record.EntityName, nameof(Category), StringComparison.OrdinalIgnoreCase))
            {
                return record.EntityId;
            }
        }

        var name = string.IsNullOrWhiteSpace(settings.NewModelsCategoryName)
            ? "Yeni Eklenen Modeller"
            : settings.NewModelsCategoryName.Trim();

        var categories = await _categoryService.GetAllCategoriesAsync(showHidden: true);
        var match = categories.FirstOrDefault(c =>
            !c.Deleted && string.Equals(c.Name, name, StringComparison.OrdinalIgnoreCase));

        return match?.Id ?? 0;
    }
}


