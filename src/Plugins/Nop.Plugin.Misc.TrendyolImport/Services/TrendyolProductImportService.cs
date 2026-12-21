using System.Globalization;
using System.Text.Json;
using Nop.Core.Domain.Catalog;
using Nop.Core.Domain.Common;
using Nop.Core.Domain.Tax;
using Nop.Data;
using Nop.Services.Catalog;
using Nop.Services.Common;
using Nop.Services.Configuration;
using Nop.Services.Media;
using Nop.Services.Seo;
using Nop.Services.Tax;

namespace Nop.Plugin.Misc.TrendyolImport.Services;

public sealed class TrendyolProductImportService
{
    private static readonly StringComparer TurkishIgnoreCase = StringComparer.Create(CultureInfo.GetCultureInfo("tr-TR"), true);

    private readonly TrendyolApiClient _apiClient;
    private readonly CatalogSettings _catalogSettings;
    private readonly ICategoryService _categoryService;
    private readonly ICategoryTemplateService _categoryTemplateService;
    private readonly IGenericAttributeService _genericAttributeService;
    private readonly IManufacturerService _manufacturerService;
    private readonly IManufacturerTemplateService _manufacturerTemplateService;
    private readonly IPictureService _pictureService;
    private readonly IProductAttributeParser _productAttributeParser;
    private readonly IProductAttributeService _productAttributeService;
    private readonly IProductService _productService;
    private readonly IProductTemplateService _productTemplateService;
    private readonly IRepository<GenericAttribute> _genericAttributeRepository;
    private readonly ISettingService _settingService;
    private readonly ISpecificationAttributeService _specificationAttributeService;
    private readonly ITaxCategoryService _taxCategoryService;
    private readonly IUrlRecordService _urlRecordService;

    public TrendyolProductImportService(TrendyolApiClient apiClient,
        CatalogSettings catalogSettings,
        ICategoryService categoryService,
        ICategoryTemplateService categoryTemplateService,
        IGenericAttributeService genericAttributeService,
        IManufacturerService manufacturerService,
        IManufacturerTemplateService manufacturerTemplateService,
        IPictureService pictureService,
        IProductAttributeParser productAttributeParser,
        IProductAttributeService productAttributeService,
        IProductService productService,
        IProductTemplateService productTemplateService,
        IRepository<GenericAttribute> genericAttributeRepository,
        ISettingService settingService,
        ISpecificationAttributeService specificationAttributeService,
        ITaxCategoryService taxCategoryService,
        IUrlRecordService urlRecordService)
    {
        _apiClient = apiClient;
        _catalogSettings = catalogSettings;
        _categoryService = categoryService;
        _categoryTemplateService = categoryTemplateService;
        _genericAttributeService = genericAttributeService;
        _manufacturerService = manufacturerService;
        _manufacturerTemplateService = manufacturerTemplateService;
        _pictureService = pictureService;
        _productAttributeParser = productAttributeParser;
        _productAttributeService = productAttributeService;
        _productService = productService;
        _productTemplateService = productTemplateService;
        _genericAttributeRepository = genericAttributeRepository;
        _settingService = settingService;
        _specificationAttributeService = specificationAttributeService;
        _taxCategoryService = taxCategoryService;
        _urlRecordService = urlRecordService;
    }

    #region Import

    public async Task<TrendyolProductImportResult> ImportAllAsync(Action<int, int> reportProgress, CancellationToken cancellationToken)
    {
        var settings = await _settingService.LoadSettingAsync<TrendyolImportSettings>();
        var result = new TrendyolProductImportResult();

        var listings = await GetAllListingsAsync(settings, cancellationToken);
        await NormalizePricesToTryAsync(listings, result, cancellationToken);
        var groups = listings
            .Where(item => !string.IsNullOrWhiteSpace(item.ProductMainId) || !string.IsNullOrWhiteSpace(item.Barcode))
            .GroupBy(item => FirstNonEmpty(item.ProductMainId, item.Barcode).Trim(), StringComparer.OrdinalIgnoreCase)
            .ToList();
        result.Total = groups.Count;
        reportProgress?.Invoke(0, result.Total);

        var context = await CreateContextAsync(settings);
        foreach (var group in groups)
        {
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                var variants = group
                    .OrderByDescending(item => item.OnSale)
                    .ThenByDescending(item => item.Quantity > 0)
                    .ThenBy(item => item.Barcode, StringComparer.Ordinal)
                    .ToList();
                switch (await ImportGroupAsync(group.Key, variants, settings, context, result, cancellationToken))
                {
                    case ImportOutcome.Created: result.Created++; break;
                    case ImportOutcome.Updated: result.Updated++; break;
                    default: result.Skipped++; break;
                }
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception exception)
            {
                result.Failed++;
                result.AddError($"{group.Key}: {exception.Message}");
            }
            finally
            {
                result.Processed++;
                reportProgress?.Invoke(result.Processed, result.Total);
            }
        }

        if (settings.UnpublishMissingProducts)
        {
            if (groups.Count == 0)
                result.AddError("Trendyol'dan hiç ürün dönmedi; güvenlik için mevcut Trendyol ürünleri yayından kaldırılmadı.");
            else
                await UnpublishMissingProductsAsync(groups.Select(group => group.Key).ToHashSet(StringComparer.OrdinalIgnoreCase), context, result, cancellationToken);
        }

        return result;
    }

    private async Task<List<TrendyolProduct>> GetAllListingsAsync(TrendyolImportSettings settings, CancellationToken cancellationToken)
    {
        var contents = new List<TrendyolContent>();
        var page = 0;
        string nextPageToken = null;
        while (true)
        {
            var response = await _apiClient.GetApprovedContentsPageAsync(page, TrendyolImportDefaults.PageSize, nextPageToken, cancellationToken);
            if (response.Content.Count == 0)
                break;
            contents.AddRange(response.Content.Where(item => item is not null));
            page++;
            if (page >= response.TotalPages)
                break;

            if (nextPageToken is not null || page * TrendyolImportDefaults.PageSize >= TrendyolImportDefaults.MaxPagedItems)
            {
                // The import must see the whole catalog, otherwise missing products would be unpublished by mistake.
                nextPageToken = response.NextPageToken;
                if (string.IsNullOrWhiteSpace(nextPageToken))
                    throw new InvalidOperationException("Trendyol 10.000 kayıttan sonrası için sayfa anahtarı (nextPageToken) döndürmedi; eksik aktarımı önlemek için işlem durduruldu.");
            }
        }

        var listings = new List<TrendyolProduct>();
        foreach (var content in contents)
        {
            var imageUrls = (content.Images ?? new List<TrendyolImage>())
                .Select(image => NormalizeImageUrl(image?.Url))
                .Where(url => url is not null)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
            var contentAttributes = (content.Attributes ?? new List<TrendyolAttribute>()).Where(attribute => attribute is not null).ToList();

            foreach (var variant in content.Variants ?? new List<TrendyolVariant>())
            {
                if (variant is null || string.IsNullOrWhiteSpace(variant.Barcode))
                    continue;
                if (variant.Archived && !settings.IncludeArchived)
                    continue;

                listings.Add(new TrendyolProduct
                {
                    Barcode = variant.Barcode.Trim(),
                    StockCode = variant.StockCode?.Trim(),
                    ProductMainId = FirstNonEmpty(content.ProductMainId, content.ContentId?.ToString(CultureInfo.InvariantCulture), variant.Barcode).Trim(),
                    Title = content.Title,
                    Description = content.Description,
                    Brand = content.Brand?.Name,
                    CategoryName = content.Category?.Name,
                    SalePrice = variant.Price?.SalePrice ?? 0,
                    ListPrice = variant.Price?.ListPrice ?? 0,
                    Currency = FirstNonEmpty(variant.Price?.CurrencyType, variant.Price?.Currency, variant.CurrencyType, content.CurrencyType),
                    Quantity = variant.Stock?.Quantity ?? 0,
                    VatRate = variant.VatRate,
                    Archived = variant.Archived,
                    OnSale = variant.OnSale,
                    ImageUrls = imageUrls,
                    // Variant attributes (e.g. Beden) take precedence over content attributes (e.g. Renk).
                    Attributes = (variant.Attributes ?? new List<TrendyolAttribute>()).Where(attribute => attribute is not null)
                        .Concat(contentAttributes)
                        .ToList()
                });
            }
        }

        return listings;
    }

    /// <summary>
    /// nopCommerce stores product prices in the primary store currency, which is TRY.
    /// Trendyol TR sale prices are already TL and are kept as-is. A price that arrives
    /// with an explicit foreign currency (USD, EUR, ...) is converted with the TCMB forex selling rate
    /// so the customer sees TL, not the foreign amount.
    /// </summary>
    private async Task NormalizePricesToTryAsync(List<TrendyolProduct> listings, TrendyolProductImportResult result, CancellationToken cancellationToken)
    {
        var foreignCodes = listings
            .Select(item => NormalizeCurrency(item.Currency))
            .Where(code => code != "TRY")
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        if (foreignCodes.Count == 0)
            return;

        var rates = await _apiClient.GetTryPerUnitRatesAsync(cancellationToken);
        foreach (var code in foreignCodes)
        {
            if (!rates.TryGetValue(code, out var rate) || rate <= 0)
                throw new InvalidOperationException($"Trendyol fiyatı {code} olarak geldi; TL karşılığı için kur bulunamadı. Müşteriye döviz tutarı yazılmadı.");
        }

        foreach (var item in listings)
        {
            var code = NormalizeCurrency(item.Currency);
            if (code == "TRY")
                continue;
            var rate = rates[code];
            item.SalePrice = RoundMoney(item.SalePrice * rate);
            item.ListPrice = RoundMoney(item.ListPrice * rate);
            item.Currency = "TRY";
        }

        result.AddError("Döviz fiyatlar TCMB satış kuru ile TL'ye çevrildi: " +
            string.Join(", ", foreignCodes.Select(code => $"{code}={rates[code].ToString("0.####", CultureInfo.InvariantCulture)}")) + ".");
    }

    private static string NormalizeCurrency(string currency)
    {
        currency = currency?.Trim().ToUpperInvariant();
        return string.IsNullOrEmpty(currency) || currency is "TRY" or "TL" or "TRL" ? "TRY" : currency;
    }

    private static decimal RoundMoney(decimal amount) =>
        Math.Round(amount, 2, MidpointRounding.AwayFromZero);

    private static string NormalizeImageUrl(string url)
    {
        url = url?.Trim();
        if (string.IsNullOrEmpty(url))
            return null;
        if (url.StartsWith("//", StringComparison.Ordinal))
            url = "https:" + url;
        else if (url.StartsWith('/'))
            url = TrendyolImportDefaults.ImageCdnBaseUrl + url;

        return Uri.TryCreate(url, UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)
            ? uri.ToString()
            : null;
    }

    private async Task UnpublishMissingProductsAsync(ISet<string> importedMainIds, ImportContext context,
        TrendyolProductImportResult result, CancellationToken cancellationToken)
    {
        foreach (var (productMainId, productId) in context.ProductIdsByMainId)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (importedMainIds.Contains(productMainId))
                continue;

            var product = await _productService.GetProductByIdAsync(productId);
            if (product is not { Deleted: false, Published: true })
                continue;

            product.Published = false;
            product.UpdatedOnUtc = DateTime.UtcNow;
            await _productService.UpdateProductAsync(product);
            await _genericAttributeService.SaveAttributeAsync(product, TrendyolImportDefaults.AutoUnpublishedAttribute, true);
            result.Unpublished++;
        }
    }

    private async Task<ImportContext> CreateContextAsync(TrendyolImportSettings settings)
    {
        var productIdsByMainId = (await _genericAttributeRepository.Table
                .Where(attribute => attribute.KeyGroup == nameof(Product) && attribute.Key == TrendyolImportDefaults.ProductMainIdAttribute)
                .ToListAsync())
            .Where(attribute => !string.IsNullOrWhiteSpace(attribute.Value))
            .GroupBy(attribute => attribute.Value.Trim(), StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => group.Max(attribute => attribute.EntityId), StringComparer.OrdinalIgnoreCase);

        var configuredVariantNames = (settings.VariantAttributeNames ?? string.Empty)
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Distinct(TurkishIgnoreCase)
            .ToList();

        return new ImportContext
        {
            ProductIdsByMainId = productIdsByMainId,
            Categories = (await _categoryService.GetAllCategoriesAsync(showHidden: true)).ToList(),
            Manufacturers = (await _manufacturerService.GetAllManufacturersAsync(showHidden: true, pageSize: int.MaxValue)).ToList(),
            TaxCategories = (await _taxCategoryService.GetAllTaxCategoriesAsync()).ToList(),
            ProductTemplateId = (await _productTemplateService.GetAllProductTemplatesAsync()).FirstOrDefault()?.Id ?? 0,
            CategoryTemplateId = (await _categoryTemplateService.GetAllCategoryTemplatesAsync()).FirstOrDefault()?.Id ?? 0,
            ManufacturerTemplateId = (await _manufacturerTemplateService.GetAllManufacturerTemplatesAsync()).FirstOrDefault()?.Id ?? 0,
            VariantAttributeNames = configuredVariantNames,
            ExcludedSpecificationNames = (settings.ExcludedSpecificationAttributeNames ?? string.Empty)
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .ToHashSet(TurkishIgnoreCase),
            SpecificationAttributes = settings.SyncSpecificationAttributes
                ? (await _specificationAttributeService.GetAllSpecificationAttributesAsync())
                    .GroupBy(attribute => attribute.Name?.Trim() ?? string.Empty, TurkishIgnoreCase)
                    .ToDictionary(group => group.Key, group => group.First(), TurkishIgnoreCase)
                : new Dictionary<string, SpecificationAttribute>(TurkishIgnoreCase)
        };
    }

    private async Task<ImportOutcome> ImportGroupAsync(string productMainId, IList<TrendyolProduct> variants,
        TrendyolImportSettings settings, ImportContext context, TrendyolProductImportResult result, CancellationToken cancellationToken)
    {
        var main = variants[0];
        var (product, skip) = await FindProductAsync(productMainId, settings, context, result);
        if (skip)
            return ImportOutcome.Skipped;

        var isNew = product is null;
        product ??= CreateProduct(context);

        var name = Truncate(FirstNonEmpty(main.Title, productMainId).Trim(), 400);
        if (isNew)
        {
            product.Sku = Truncate(productMainId, 400);
            product.MetaTitle = name;
            product.Published = settings.PublishNewProducts && variants.Any(item => item.OnSale && !item.Archived);
        }
        else if (await _genericAttributeService.GetAttributeAsync<bool>(product, TrendyolImportDefaults.AutoUnpublishedAttribute))
        {
            // Only products this plugin unpublished are re-published; manual unpublishing is respected.
            product.Published = true;
            await _genericAttributeService.SaveAttributeAsync<bool?>(product, TrendyolImportDefaults.AutoUnpublishedAttribute, null);
        }
        if (isNew || settings.SyncName)
            product.Name = name;
        if (isNew || settings.SyncDescriptions)
            product.FullDescription = main.Description ?? string.Empty;

        if (isNew || settings.SyncPrice)
        {
            var cheapest = variants.Where(item => item.SalePrice > 0).OrderBy(item => item.SalePrice).FirstOrDefault();
            product.Price = cheapest?.SalePrice ?? 0;
            product.OldPrice = cheapest is not null && cheapest.ListPrice > cheapest.SalePrice ? cheapest.ListPrice : 0;
            if (cheapest is null)
                result.AddError($"{productMainId}: Trendyol'da pozitif satış fiyatı yok; fiyat 0 olarak kaydedildi.");
        }

        if (isNew || settings.SyncStock)
            product.StockQuantity = variants.Sum(item => Math.Max(0, item.Quantity));

        if (variants.Count == 1 && (isNew || settings.SyncVariants))
        {
            product.Gtin = Truncate(main.Barcode ?? string.Empty, 400);
            product.ManufacturerPartNumber = Truncate(main.StockCode ?? string.Empty, 400);
        }

        if (settings.SyncVatRate)
            await ApplyVatRateAsync(product, main, context);

        product.UpdatedOnUtc = DateTime.UtcNow;
        if (isNew)
        {
            await _productService.InsertProductAsync(product);
            var seName = await _urlRecordService.ValidateSeNameAsync(product, null, product.Name, true);
            await _urlRecordService.SaveSlugAsync(product, seName, 0);
        }
        else
            await _productService.UpdateProductAsync(product);

        if (!context.ProductIdsByMainId.TryGetValue(productMainId, out var mappedId) || mappedId != product.Id)
        {
            await _genericAttributeService.SaveAttributeAsync(product, TrendyolImportDefaults.ProductMainIdAttribute, productMainId);
            context.ProductIdsByMainId[productMainId] = product.Id;
        }

        IDictionary<string, ProductAttributeCombination> combinationsByBarcode = new Dictionary<string, ProductAttributeCombination>();
        if (isNew || settings.SyncVariants)
        {
            combinationsByBarcode = await SyncVariantsAsync(product, variants, isNew, settings, context, result, cancellationToken);
            var manageByAttributes = combinationsByBarcode.Count > 0;
            var inventoryMethod = manageByAttributes ? ManageInventoryMethod.ManageStockByAttributes : ManageInventoryMethod.ManageStock;
            if (product.ManageInventoryMethod != inventoryMethod || product.AllowAddingOnlyExistingAttributeCombinations != manageByAttributes)
            {
                product.ManageInventoryMethod = inventoryMethod;
                product.AllowAddingOnlyExistingAttributeCombinations = manageByAttributes;
                await _productService.UpdateProductAsync(product);
            }
        }

        if (isNew || settings.SyncCategory)
            await SyncCategoryAsync(product, main.CategoryName, settings, context, result);

        if (isNew || settings.SyncManufacturer)
            await SyncManufacturerAsync(product, main.Brand, settings, context, result);

        if (isNew || settings.SyncPictures)
            await SyncPicturesAsync(product, variants, combinationsByBarcode, result, cancellationToken);

        if (settings.SyncSpecificationAttributes)
            await SyncSpecificationAttributesAsync(product, variants, context, cancellationToken);

        return isNew ? ImportOutcome.Created : ImportOutcome.Updated;
    }

    private async Task<(Product Product, bool Skip)> FindProductAsync(string productMainId, TrendyolImportSettings settings,
        ImportContext context, TrendyolProductImportResult result)
    {
        if (context.ProductIdsByMainId.TryGetValue(productMainId, out var productId))
        {
            var mapped = await _productService.GetProductByIdAsync(productId);
            if (mapped is { Deleted: false })
                return (mapped, false);
        }

        var bySku = await _productService.GetProductBySkuAsync(productMainId);
        if (bySku is null)
            return (null, false);
        if (settings.MatchExistingBySku)
            return (bySku, false);

        result.AddError($"{productMainId}: aynı SKU ile Trendyol dışında oluşturulmuş bir ürün var (#{bySku.Id}); üzerine yazılmadı. Eşleştirmek için ayarlardan 'Mevcut ürünleri SKU ile eşleştir' seçeneğini açın.");
        return (null, true);
    }

    private Product CreateProduct(ImportContext context) => new()
    {
        ProductType = ProductType.SimpleProduct,
        ProductTemplateId = context.ProductTemplateId,
        VisibleIndividually = true,
        AllowCustomerReviews = true,
        IsShipEnabled = true,
        ManageInventoryMethod = ManageInventoryMethod.ManageStock,
        DisplayStockAvailability = true,
        NotifyAdminForQuantityBelow = 1,
        OrderMinimumQuantity = 1,
        OrderMaximumQuantity = 10000,
        CreatedOnUtc = DateTime.UtcNow
    };

    #endregion

    #region Variants

    private async Task<IDictionary<string, ProductAttributeCombination>> SyncVariantsAsync(Product product, IList<TrendyolProduct> variants,
        bool isNew, TrendyolImportSettings settings, ImportContext context, TrendyolProductImportResult result, CancellationToken cancellationToken)
    {
        var combinationsByBarcode = new Dictionary<string, ProductAttributeCombination>(StringComparer.OrdinalIgnoreCase);
        var attributeNames = ResolveVariantAttributeNames(variants, context.VariantAttributeNames);
        var managedNames = context.VariantAttributeNames.Append(TrendyolImportDefaults.FallbackVariantAttributeName).ToHashSet(TurkishIgnoreCase);

        var mappings = await _productAttributeService.GetProductAttributeMappingsByProductIdAsync(product.Id);
        foreach (var mapping in mappings.ToList())
        {
            var attribute = await _productAttributeService.GetProductAttributeByIdAsync(mapping.ProductAttributeId);
            if (attribute is null || !managedNames.Contains(attribute.Name) || attributeNames.Contains(attribute.Name, TurkishIgnoreCase))
                continue;
            await _productAttributeService.DeleteProductAttributeMappingAsync(mapping);
            mappings.Remove(mapping);
        }

        if (attributeNames.Count == 0)
            return combinationsByBarcode;

        var existingCombinations = (await _productAttributeService.GetAllProductAttributeCombinationsAsync(product.Id)).ToList();

        var attributeSlots = new List<(string Name, ProductAttributeMapping Mapping, Dictionary<string, ProductAttributeValue> Values)>();
        for (var index = 0; index < attributeNames.Count; index++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var attributeName = attributeNames[index];
            var attribute = await GetOrCreateAttributeAsync(attributeName);
            var mapping = await GetOrCreateMappingAsync(product, attribute, mappings, index);
            var isRequired = variants.All(item => !string.IsNullOrWhiteSpace(GetVariantValue(item, attributeName)));
            if (mapping.IsRequired != isRequired)
            {
                mapping.IsRequired = isRequired;
                await _productAttributeService.UpdateProductAttributeMappingAsync(mapping);
            }
            var values = await GetOrCreateValuesAsync(mapping, variants.Select(item => GetVariantValue(item, attributeName)), IsColorName(attributeName));
            attributeSlots.Add((attributeName, mapping, values));
        }

        var usedXml = new HashSet<string>(StringComparer.Ordinal);
        foreach (var variant in variants)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var attributesXml = string.Empty;
            foreach (var (attributeName, mapping, values) in attributeSlots)
            {
                var value = GetVariantValue(variant, attributeName);
                if (!string.IsNullOrWhiteSpace(value) && values.TryGetValue(value, out var attributeValue))
                    attributesXml = _productAttributeParser.AddProductAttribute(attributesXml, mapping, attributeValue.Id.ToString(CultureInfo.InvariantCulture));
            }

            if (string.IsNullOrWhiteSpace(attributesXml) || !usedXml.Add(attributesXml))
            {
                result.AddError($"{product.Sku}: {variant.Barcode} barkodlu varyant diğer varyantlardan ayırt edilemedi; kombinasyon oluşturulmadı.");
                continue;
            }

            var barcode = variant.Barcode?.Trim() ?? string.Empty;
            var combination = existingCombinations.FirstOrDefault(item => !string.IsNullOrEmpty(barcode) && string.Equals(item.Gtin, barcode, StringComparison.OrdinalIgnoreCase))
                ?? existingCombinations.FirstOrDefault(item => item.AttributesXml == attributesXml);
            var isNewCombination = combination is null;
            combination ??= new ProductAttributeCombination { ProductId = product.Id, NotifyAdminForQuantityBelow = 1 };

            combination.AttributesXml = attributesXml;
            combination.Gtin = barcode;
            combination.Sku = FirstNonEmpty(variant.StockCode, barcode);
            if (isNew || isNewCombination || settings.SyncStock)
                combination.StockQuantity = Math.Max(0, variant.Quantity);
            if (isNew || isNewCombination || settings.SyncPrice)
            {
                // Absolute TL price of this size/color. Null falls back to the product price and would hide a variant amount.
                combination.OverriddenPrice = variant.SalePrice > 0 ? variant.SalePrice : null;
            }

            if (isNewCombination)
                await _productAttributeService.InsertProductAttributeCombinationAsync(combination);
            else
            {
                await _productAttributeService.UpdateProductAttributeCombinationAsync(combination);
                existingCombinations.Remove(combination);
            }

            if (!string.IsNullOrEmpty(barcode))
                combinationsByBarcode[barcode] = combination;
        }

        foreach (var stale in existingCombinations)
            await _productAttributeService.DeleteProductAttributeCombinationAsync(stale);

        return combinationsByBarcode;
    }

    /// <summary>
    /// Variant-defining attributes are the configured ones (Renk, Beden, ...) whose values differ inside the model group.
    /// </summary>
    private static List<string> ResolveVariantAttributeNames(IList<TrendyolProduct> variants, IList<string> configuredNames)
    {
        if (variants.Count < 2)
            return new List<string>();

        var names = configuredNames
            .Where(name => variants.Select(item => GetVariantValue(item, name))
                .Where(value => !string.IsNullOrWhiteSpace(value))
                .Distinct(TurkishIgnoreCase)
                .Count() > 1)
            .ToList();

        if (names.Count == 0)
            names.Add(TrendyolImportDefaults.FallbackVariantAttributeName);
        return names;
    }

    private static string GetVariantValue(TrendyolProduct variant, string attributeName)
    {
        if (TurkishIgnoreCase.Equals(attributeName, TrendyolImportDefaults.FallbackVariantAttributeName))
            return variant.Barcode?.Trim();

        var value = variant.Attributes?
            .FirstOrDefault(attribute => TurkishIgnoreCase.Equals(attribute?.AttributeName?.Trim(), attributeName))?
            .AttributeValue?.Trim();
        if (!string.IsNullOrWhiteSpace(value))
            return value;

        return null;
    }

    private async Task<ProductAttribute> GetOrCreateAttributeAsync(string name)
    {
        var attribute = (await _productAttributeService.GetAllProductAttributesAsync())
            .FirstOrDefault(item => TurkishIgnoreCase.Equals(item.Name?.Trim(), name));
        if (attribute is not null)
            return attribute;

        attribute = new ProductAttribute { Name = name };
        await _productAttributeService.InsertProductAttributeAsync(attribute);
        return attribute;
    }

    private async Task<ProductAttributeMapping> GetOrCreateMappingAsync(Product product, ProductAttribute attribute,
        IList<ProductAttributeMapping> mappings, int displayOrder)
    {
        var mapping = mappings.FirstOrDefault(item => item.ProductAttributeId == attribute.Id);
        if (mapping is not null)
        {
            if (mapping.AttributeControlType == AttributeControlType.DropdownList)
            {
                mapping.AttributeControlType = AttributeControlType.RadioList;
                await _productAttributeService.UpdateProductAttributeMappingAsync(mapping);
            }

            return mapping;
        }

        mapping = new ProductAttributeMapping
        {
            ProductId = product.Id,
            ProductAttributeId = attribute.Id,
            AttributeControlType = AttributeControlType.RadioList,
            IsRequired = true,
            DisplayOrder = displayOrder
        };
        await _productAttributeService.InsertProductAttributeMappingAsync(mapping);
        mappings.Add(mapping);
        return mapping;
    }

    private static bool IsColorName(string attributeName) =>
        attributeName.Contains("renk", StringComparison.OrdinalIgnoreCase)
        || attributeName.Contains("color", StringComparison.OrdinalIgnoreCase)
        || attributeName.Contains("colour", StringComparison.OrdinalIgnoreCase);

    private async Task<Dictionary<string, ProductAttributeValue>> GetOrCreateValuesAsync(ProductAttributeMapping mapping, IEnumerable<string> values, bool isColor)
    {
        var existing = await _productAttributeService.GetProductAttributeValuesAsync(mapping.Id);
        var result = existing
            .GroupBy(value => value.Name.Trim(), TurkishIgnoreCase)
            .ToDictionary(group => group.Key, group => group.First(), TurkishIgnoreCase);

        var ordered = values
            .Where(value => !string.IsNullOrWhiteSpace(value))
            .Select(value => value.Trim())
            .Distinct(TurkishIgnoreCase)
            .OrderBy(value => decimal.TryParse(value.Replace(',', '.'), NumberStyles.Number, CultureInfo.InvariantCulture, out _) ? 0 : 1)
            .ThenBy(value => decimal.TryParse(value.Replace(',', '.'), NumberStyles.Number, CultureInfo.InvariantCulture, out var number) ? number : 0)
            .ThenBy(value => value, TurkishIgnoreCase);

        foreach (var name in ordered)
        {
            var hex = isColor ? ElileColorPalette.HexFor(name) : null;
            if (result.TryGetValue(name, out var current))
            {
                if (isColor && !string.Equals(current.ColorSquaresRgb, hex, StringComparison.OrdinalIgnoreCase))
                {
                    current.ColorSquaresRgb = hex;
                    await _productAttributeService.UpdateProductAttributeValueAsync(current);
                }
                continue;
            }
            var value = new ProductAttributeValue
            {
                ProductAttributeMappingId = mapping.Id,
                AttributeValueType = AttributeValueType.Simple,
                Name = name,
                ColorSquaresRgb = hex,
                DisplayOrder = result.Count
            };
            await _productAttributeService.InsertProductAttributeValueAsync(value);
            result[name] = value;
        }

        return result;
    }

    #endregion

    #region Catalog

    private async Task ApplyVatRateAsync(Product product, TrendyolProduct main, ImportContext context)
    {
        if (main.VatRate is not { } rate || rate < 0 || rate > 100)
            return;

        var name = $"KDV %{rate.ToString("0.##", CultureInfo.InvariantCulture)}";
        var taxCategory = context.TaxCategories.FirstOrDefault(item => TurkishIgnoreCase.Equals(item.Name?.Trim(), name));
        if (taxCategory is null)
        {
            taxCategory = new TaxCategory { Name = name, DisplayOrder = context.TaxCategories.Count };
            await _taxCategoryService.InsertTaxCategoryAsync(taxCategory);
            context.TaxCategories.Add(taxCategory);

            // Used by the built-in fixed-rate tax provider; country/state/zip mode needs its own rate rows.
            var fixedRateKey = $"Tax.TaxProvider.FixedOrByCountryStateZip.TaxCategoryId{taxCategory.Id}";
            if (await _settingService.GetSettingAsync(fixedRateKey) is null)
                await _settingService.SetSettingAsync(fixedRateKey, rate);
        }

        product.TaxCategoryId = taxCategory.Id;
    }

    private async Task SyncCategoryAsync(Product product, string categoryName, TrendyolImportSettings settings,
        ImportContext context, TrendyolProductImportResult result)
    {
        categoryName = categoryName?.Trim();
        if (string.IsNullOrWhiteSpace(categoryName))
            return;

        var category = context.Categories.FirstOrDefault(item => !item.Deleted && TurkishIgnoreCase.Equals(item.Name?.Trim(), categoryName));
        if (category is null)
        {
            if (!settings.CreateMissingCategories)
                return;

            category = new Category
            {
                Name = categoryName,
                CategoryTemplateId = context.CategoryTemplateId,
                PageSize = _catalogSettings.DefaultCategoryPageSize,
                PageSizeOptions = _catalogSettings.DefaultCategoryPageSizeOptions,
                AllowCustomersToSelectPageSize = true,
                Published = settings.PublishNewProducts,
                CreatedOnUtc = DateTime.UtcNow,
                UpdatedOnUtc = DateTime.UtcNow
            };
            await _categoryService.InsertCategoryAsync(category);
            var seName = await _urlRecordService.ValidateSeNameAsync(category, null, category.Name, true);
            await _urlRecordService.SaveSlugAsync(category, seName, 0);
            context.Categories.Add(category);
            result.AddError($"Yeni kategori oluşturuldu: '{categoryName}'. Kategori ağacındaki yerini kontrol edin.");
        }

        var previousCategoryId = await _genericAttributeService.GetAttributeAsync<int>(product, TrendyolImportDefaults.CategoryIdAttribute);
        var productCategories = await _categoryService.GetProductCategoriesByProductIdAsync(product.Id, showHidden: true);
        if (previousCategoryId > 0 && previousCategoryId != category.Id)
            foreach (var oldMapping in productCategories.Where(item => item.CategoryId == previousCategoryId).ToList())
                await _categoryService.DeleteProductCategoryAsync(oldMapping);

        if (!productCategories.Any(item => item.CategoryId == category.Id))
            await _categoryService.InsertProductCategoryAsync(new ProductCategory { ProductId = product.Id, CategoryId = category.Id });

        if (previousCategoryId != category.Id)
            await _genericAttributeService.SaveAttributeAsync(product, TrendyolImportDefaults.CategoryIdAttribute, category.Id);
    }

    private async Task SyncManufacturerAsync(Product product, string brandName, TrendyolImportSettings settings,
        ImportContext context, TrendyolProductImportResult result)
    {
        brandName = brandName?.Trim();
        if (string.IsNullOrWhiteSpace(brandName))
            return;

        var manufacturer = context.Manufacturers.FirstOrDefault(item => !item.Deleted && TurkishIgnoreCase.Equals(item.Name?.Trim(), brandName));
        if (manufacturer is null)
        {
            manufacturer = new Manufacturer
            {
                Name = brandName,
                ManufacturerTemplateId = context.ManufacturerTemplateId,
                PageSize = _catalogSettings.DefaultManufacturerPageSize,
                PageSizeOptions = _catalogSettings.DefaultManufacturerPageSizeOptions,
                AllowCustomersToSelectPageSize = true,
                Published = settings.PublishNewProducts,
                CreatedOnUtc = DateTime.UtcNow,
                UpdatedOnUtc = DateTime.UtcNow
            };
            await _manufacturerService.InsertManufacturerAsync(manufacturer);
            var seName = await _urlRecordService.ValidateSeNameAsync(manufacturer, null, manufacturer.Name, true);
            await _urlRecordService.SaveSlugAsync(manufacturer, seName, 0);
            context.Manufacturers.Add(manufacturer);
            result.AddError($"Yeni marka oluşturuldu: '{brandName}'.");
        }

        var previousManufacturerId = await _genericAttributeService.GetAttributeAsync<int>(product, TrendyolImportDefaults.ManufacturerIdAttribute);
        var productManufacturers = await _manufacturerService.GetProductManufacturersByProductIdAsync(product.Id, showHidden: true);
        if (previousManufacturerId > 0 && previousManufacturerId != manufacturer.Id)
            foreach (var oldMapping in productManufacturers.Where(item => item.ManufacturerId == previousManufacturerId).ToList())
                await _manufacturerService.DeleteProductManufacturerAsync(oldMapping);

        if (!productManufacturers.Any(item => item.ManufacturerId == manufacturer.Id))
            await _manufacturerService.InsertProductManufacturerAsync(new ProductManufacturer { ProductId = product.Id, ManufacturerId = manufacturer.Id });

        if (previousManufacturerId != manufacturer.Id)
            await _genericAttributeService.SaveAttributeAsync(product, TrendyolImportDefaults.ManufacturerIdAttribute, manufacturer.Id);
    }

    /// <summary>
    /// Maps every Trendyol attribute value of the model to a filterable specification attribute option.
    /// Only options added by this plugin are removed later; manually added specifications stay.
    /// </summary>
    private async Task SyncSpecificationAttributesAsync(Product product, IList<TrendyolProduct> variants,
        ImportContext context, CancellationToken cancellationToken)
    {
        var variantAttributeNames = ResolveVariantAttributeNames(variants, context.VariantAttributeNames).ToHashSet(TurkishIgnoreCase);
        var attributeValues = variants
            .SelectMany(item => item.Attributes ?? new List<TrendyolAttribute>())
            .Where(attribute => !string.IsNullOrWhiteSpace(attribute.AttributeName) && !string.IsNullOrWhiteSpace(attribute.AttributeValue))
            .Where(attribute => !context.ExcludedSpecificationNames.Contains(attribute.AttributeName.Trim()))
            .GroupBy(attribute => attribute.AttributeName.Trim(), TurkishIgnoreCase)
            .Select(group => (Name: group.Key, Values: group.Select(attribute => attribute.AttributeValue.Trim()).Distinct(TurkishIgnoreCase).ToList()))
            .ToList();

        var desired = new List<(int OptionId, bool ShowOnProductPage)>();
        foreach (var (name, values) in attributeValues)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var attribute = await GetOrCreateSpecificationAttributeAsync(name, context);
            foreach (var value in values)
            {
                var option = await GetOrCreateSpecificationOptionAsync(attribute, value, context);
                if (desired.All(item => item.OptionId != option.Id))
                    desired.Add((option.Id, !variantAttributeNames.Contains(name)));
            }
        }

        var previousJson = await _genericAttributeService.GetAttributeAsync<string>(product, TrendyolImportDefaults.SpecificationOptionIdsAttribute);
        var previousIds = DeserializeIdList(previousJson);
        var desiredIds = desired.Select(item => item.OptionId).ToHashSet();
        var existing = await _specificationAttributeService.GetProductSpecificationAttributesAsync(product.Id);

        foreach (var mapping in existing.Where(item => previousIds.Contains(item.SpecificationAttributeOptionId) && !desiredIds.Contains(item.SpecificationAttributeOptionId)).ToList())
            await _specificationAttributeService.DeleteProductSpecificationAttributeAsync(mapping);

        for (var index = 0; index < desired.Count; index++)
        {
            var (optionId, showOnProductPage) = desired[index];
            if (existing.Any(item => item.SpecificationAttributeOptionId == optionId))
                continue;
            await _specificationAttributeService.InsertProductSpecificationAttributeAsync(new ProductSpecificationAttribute
            {
                ProductId = product.Id,
                AttributeType = SpecificationAttributeType.Option,
                SpecificationAttributeOptionId = optionId,
                AllowFiltering = true,
                ShowOnProductPage = showOnProductPage,
                DisplayOrder = index
            });
        }

        if (!desiredIds.SetEquals(previousIds))
            await _genericAttributeService.SaveAttributeAsync(product, TrendyolImportDefaults.SpecificationOptionIdsAttribute,
                desiredIds.Count == 0 ? null : JsonSerializer.Serialize(desiredIds.OrderBy(id => id)));
    }

    private async Task<SpecificationAttribute> GetOrCreateSpecificationAttributeAsync(string name, ImportContext context)
    {
        if (context.SpecificationAttributes.TryGetValue(name, out var attribute))
            return attribute;

        attribute = new SpecificationAttribute { Name = name, DisplayOrder = context.SpecificationAttributes.Count };
        await _specificationAttributeService.InsertSpecificationAttributeAsync(attribute);
        context.SpecificationAttributes[name] = attribute;
        return attribute;
    }

    private async Task<SpecificationAttributeOption> GetOrCreateSpecificationOptionAsync(SpecificationAttribute attribute, string value, ImportContext context)
    {
        if (!context.SpecificationOptions.TryGetValue(attribute.Id, out var options))
        {
            options = (await _specificationAttributeService.GetSpecificationAttributeOptionsBySpecificationAttributeAsync(attribute.Id))
                .GroupBy(option => option.Name?.Trim() ?? string.Empty, TurkishIgnoreCase)
                .ToDictionary(group => group.Key, group => group.First(), TurkishIgnoreCase);
            context.SpecificationOptions[attribute.Id] = options;
        }

        if (options.TryGetValue(value, out var option))
            return option;

        option = new SpecificationAttributeOption { SpecificationAttributeId = attribute.Id, Name = value, DisplayOrder = options.Count };
        await _specificationAttributeService.InsertSpecificationAttributeOptionAsync(option);
        options[value] = option;
        return option;
    }

    private static HashSet<int> DeserializeIdList(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
            return new HashSet<int>();
        try
        {
            return JsonSerializer.Deserialize<int[]>(json)?.ToHashSet() ?? new HashSet<int>();
        }
        catch (JsonException)
        {
            return new HashSet<int>();
        }
    }

    #endregion

    #region Pictures

    private async Task SyncPicturesAsync(Product product, IList<TrendyolProduct> variants,
        IDictionary<string, ProductAttributeCombination> combinationsByBarcode, TrendyolProductImportResult result, CancellationToken cancellationToken)
    {
        var desiredUrls = variants
            .SelectMany(item => GetImageUrls(item))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        var storedJson = await _genericAttributeService.GetAttributeAsync<string>(product, TrendyolImportDefaults.PicturesAttribute);
        var stored = DeserializePictureMap(storedJson);
        var productPictures = await _productService.GetProductPicturesByProductIdAsync(product.Id);
        var pictureIdsByUrl = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var displayOrder = 0;

        foreach (var url in desiredUrls)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (stored.TryGetValue(url, out var storedPictureId) &&
                productPictures.FirstOrDefault(item => item.PictureId == storedPictureId) is { } existing)
            {
                if (existing.DisplayOrder != displayOrder)
                {
                    existing.DisplayOrder = displayOrder;
                    await _productService.UpdateProductPictureAsync(existing);
                }
                pictureIdsByUrl[url] = storedPictureId;
                displayOrder++;
                continue;
            }

            try
            {
                var (bytes, mimeType) = await _apiClient.DownloadImageAsync(url, cancellationToken);
                if (bytes.Length == 0)
                    continue;
                var picture = await _pictureService.InsertPictureAsync(bytes, mimeType,
                    await _pictureService.GetPictureSeNameAsync(product.Name), product.Name, product.Name);
                await _productService.InsertProductPictureAsync(new ProductPicture
                {
                    ProductId = product.Id,
                    PictureId = picture.Id,
                    DisplayOrder = displayOrder++
                });
                pictureIdsByUrl[url] = picture.Id;
            }
            catch (Exception exception) when (exception is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
            {
                result.AddError($"{product.Sku}: görsel indirilemedi ({url}): {exception.Message}");
            }
        }

        var desiredSet = desiredUrls.ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var (url, pictureId) in stored)
        {
            if (desiredSet.Contains(url))
                continue;
            foreach (var productPicture in productPictures.Where(item => item.PictureId == pictureId).ToList())
                await _productService.DeleteProductPictureAsync(productPicture);
            if (await _pictureService.GetPictureByIdAsync(pictureId) is { } picture)
                await _pictureService.DeletePictureAsync(picture);
        }

        await _genericAttributeService.SaveAttributeAsync(product, TrendyolImportDefaults.PicturesAttribute, JsonSerializer.Serialize(pictureIdsByUrl));

        if (combinationsByBarcode.Count == 0)
            return;

        var managedPictureIds = pictureIdsByUrl.Values.Concat(stored.Values).ToHashSet();
        foreach (var variant in variants)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (string.IsNullOrWhiteSpace(variant.Barcode) || !combinationsByBarcode.TryGetValue(variant.Barcode.Trim(), out var combination))
                continue;

            var expected = GetImageUrls(variant)
                .Where(pictureIdsByUrl.ContainsKey)
                .Select(url => pictureIdsByUrl[url])
                .ToHashSet();
            var current = await _productAttributeService.GetProductAttributeCombinationPicturesAsync(combination.Id);
            foreach (var item in current.Where(item => managedPictureIds.Contains(item.PictureId) && !expected.Contains(item.PictureId)).ToList())
                await _productAttributeService.DeleteProductAttributeCombinationPictureAsync(item);
            foreach (var pictureId in expected.Where(id => current.All(item => item.PictureId != id)))
                await _productAttributeService.InsertProductAttributeCombinationPictureAsync(new ProductAttributeCombinationPicture
                {
                    ProductAttributeCombinationId = combination.Id,
                    PictureId = pictureId
                });
        }
    }

    private static IEnumerable<string> GetImageUrls(TrendyolProduct variant) => variant.ImageUrls ?? new List<string>();

    private static Dictionary<string, int> DeserializePictureMap(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
            return new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        try
        {
            var map = JsonSerializer.Deserialize<Dictionary<string, int>>(json);
            return map is null
                ? new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
                : new Dictionary<string, int>(map, StringComparer.OrdinalIgnoreCase);
        }
        catch (JsonException)
        {
            return new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        }
    }

    #endregion

    #region Utilities

    private static string FirstNonEmpty(params string[] values) =>
        values.FirstOrDefault(value => !string.IsNullOrWhiteSpace(value)) ?? string.Empty;

    private static string Truncate(string value, int maxLength) =>
        string.IsNullOrEmpty(value) || value.Length <= maxLength ? value : value[..maxLength];

    private enum ImportOutcome
    {
        Created,
        Updated,
        Skipped
    }

    private sealed class ImportContext
    {
        public Dictionary<string, int> ProductIdsByMainId { get; init; }
        public List<Category> Categories { get; init; }
        public List<Manufacturer> Manufacturers { get; init; }
        public List<TaxCategory> TaxCategories { get; init; }
        public int ProductTemplateId { get; init; }
        public int CategoryTemplateId { get; init; }
        public int ManufacturerTemplateId { get; init; }
        public IList<string> VariantAttributeNames { get; init; }
        public ISet<string> ExcludedSpecificationNames { get; init; }
        public Dictionary<string, SpecificationAttribute> SpecificationAttributes { get; init; }
        public Dictionary<int, Dictionary<string, SpecificationAttributeOption>> SpecificationOptions { get; } = new();
    }

    #endregion
}

public sealed class TrendyolProductImportResult
{
    private const int MaxErrors = 300;

    public int Total { get; set; }
    public int Processed { get; set; }
    public int Created { get; set; }
    public int Updated { get; set; }
    public int Skipped { get; set; }
    public int Failed { get; set; }
    public int Unpublished { get; set; }
    public List<string> Errors { get; } = new();

    public void AddError(string message)
    {
        if (Errors.Count < MaxErrors)
            Errors.Add(message);
        else if (Errors.Count == MaxErrors)
            Errors.Add("Daha fazla uyarı var; liste kısaltıldı.");
    }
}
