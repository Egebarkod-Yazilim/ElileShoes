using System.Globalization;
using System.Net;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Encodings.Web;
using Nop.Core.Domain.Catalog;
using Nop.Core.Domain.Media;
using Nop.Services.Catalog;
using Nop.Services.Configuration;
using Nop.Services.Media;
using Nop.Services.Seo;
using Nop.Services.Tax;
using Nop.Core.Domain.Tax;

namespace Nop.Plugin.Misc.Korgun.Services;

public sealed class KorgunProductImportService
{
    private const string ImportMarker = "[Korgun API import]";
    private const string CdnPictureTitlePrefix = "KorgunCdnUrl:";
    private const string ImportedLocalPictureTitlePrefix = "KorgunLocalPicture:";
    private const string CdnValidationKey = "0ae60b51-f20e-479a-8a6f-fd5c21c6142f";
    private const int PageSize = 100;
    private const int MaxImageBytes = 15 * 1024 * 1024;
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web) { PropertyNameCaseInsensitive = true };

    private readonly KorgunApiClient _apiClient;
    private readonly IProductService _productService;
    private readonly ICategoryService _categoryService;
    private readonly IManufacturerService _manufacturerService;
    private readonly IProductAttributeService _productAttributeService;
    private readonly IProductAttributeParser _productAttributeParser;
    private readonly IPictureService _pictureService;
    private readonly IUrlRecordService _urlRecordService;
    private readonly ISettingService _settingService;
    private readonly ITaxCategoryService _taxCategoryService;
    private readonly HttpClient _imageClient;

    public KorgunProductImportService(HttpClient imageClient, KorgunApiClient apiClient,
        IProductService productService, ICategoryService categoryService,
        IManufacturerService manufacturerService, IProductAttributeService productAttributeService,
        IProductAttributeParser productAttributeParser, IPictureService pictureService,
        IUrlRecordService urlRecordService, ISettingService settingService, ITaxCategoryService taxCategoryService)
    {
        _imageClient = imageClient;
        _apiClient = apiClient;
        _productService = productService;
        _categoryService = categoryService;
        _manufacturerService = manufacturerService;
        _productAttributeService = productAttributeService;
        _productAttributeParser = productAttributeParser;
        _pictureService = pictureService;
        _urlRecordService = urlRecordService;
        _settingService = settingService;
        _taxCategoryService = taxCategoryService;
    }

    public async Task<KorgunProductImportResult> ImportAllAsync(Action<int, int> reportProgress, CancellationToken cancellationToken)
    {
        var result = new KorgunProductImportResult();
        var settings = await _settingService.LoadSettingAsync<KorgunSettings>();
        var stockCards = await GetAllStockCardsAsync(cancellationToken);
        result.Total = stockCards.Count;
        var categories = await _categoryService.GetAllCategoriesAsync(showHidden: true);
        var taxCategories = await _taxCategoryService.GetAllTaxCategoriesAsync();
        var manufacturers = await _manufacturerService.GetAllManufacturersAsync(showHidden: true, pageSize: int.MaxValue);
        IReadOnlyList<KorgunCatalogItem> korgunCategories = settings.SyncCategory
            ? await GetConfiguredCatalogItemsAsync("GET /api/StockCards/GetCategories", cancellationToken, result)
            : Array.Empty<KorgunCatalogItem>();
        IReadOnlyList<KorgunCatalogItem> korgunBrands = settings.SyncManufacturer
            ? await GetConfiguredCatalogItemsAsync("GET /api/StockCards/GetBrands", cancellationToken, result)
            : Array.Empty<KorgunCatalogItem>();
        IReadOnlyDictionary<string, List<JsonNode>> barcodeNames = settings.SyncVariants
            ? await GetBarcodeNameLookupAsync(cancellationToken, result)
            : new Dictionary<string, List<JsonNode>>();
        // Korgün stock names are the stable image identity: a renamed/new stock must
        // get its image, while already imported names should reuse their local picture.
        var existingKorgunNames = settings.SyncPictures
            ? (await _productService.SearchProductsAsync(pageSize: int.MaxValue, showHidden: true))
                .Where(product => (product.AdminComment ?? string.Empty).StartsWith(ImportMarker, StringComparison.Ordinal))
                .Select(product => product.Name?.Trim())
                .Where(name => !string.IsNullOrWhiteSpace(name))
                .ToHashSet(StringComparer.OrdinalIgnoreCase)
            : new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var stockCard in stockCards)
        {
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                var stockId = GetText(stockCard, "stockId");
                if (string.IsNullOrWhiteSpace(stockId))
                {
                    result.Skipped++;
                    continue;
                }

                var detailsResponse = await _apiClient.ExecuteAsync("GET /api/StockCards/GetAllInfo",
                    new Dictionary<string, string>
                    {
                        ["StockId"] = stockId,
                        ["PageNumber"] = "1",
                        ["PageSize"] = "500",
                        ["IsPaged"] = "false",
                        ["IncludeQuatityDetail"] = "true"
                    },
                    cancellationToken: cancellationToken);
                var fullCard = ExtractStockCard(detailsResponse) ?? stockCard;
                EnrichCardVatRate(fullCard, stockCard, detailsResponse);
                if (settings.SyncVariants)
                    EnrichCardBarcodes(fullCard, stockId, barcodeNames);
                if (settings.SyncPictures)
                    await EnrichCardPicturesAsync(stockId, fullCard, cancellationToken, result);
                if (IsPassive(fullCard))
                {
                    result.Skipped++;
                    continue;
                }

                var sku = stockId.Trim();
                var name = FirstNonEmpty(GetText(fullCard, "productName"), GetText(fullCard, "description"), sku);
                var product = await _productService.GetProductBySkuAsync(sku);
                var isNew = product is null;
                var isLegacyKorgunProduct = !isNew && string.Equals(product.Sku, sku, StringComparison.OrdinalIgnoreCase) &&
                    string.Equals(product.Name?.Trim(), name, StringComparison.OrdinalIgnoreCase);
                if (!isNew && !(product.AdminComment ?? string.Empty).StartsWith(ImportMarker, StringComparison.Ordinal) && !isLegacyKorgunProduct)
                {
                    result.Skipped++;
                    result.AddError($"SKU {sku}: aynı SKU ile Korgün dışı ürün bulundu; ürünün üzerine yazılmadı.");
                    continue;
                }

                product ??= new Product
                {
                    ProductType = ProductType.SimpleProduct,
                    VisibleIndividually = true,
                    Published = false,
                    AllowCustomerReviews = true,
                    CreatedOnUtc = DateTime.UtcNow
                };

                var previousImportedCategoryId = GetStoredKorgunCategoryId(product.AdminComment);
                var previousImportedCategoryName = GetStoredKorgunCategoryName(product.AdminComment);
                MapProductFields(product, fullCard, name, sku, settings, isNew);
                SetStoredKorgunCategory(product, sku, previousImportedCategoryId);
                if (settings.SyncVatRate && !await SyncVatRateAsync(product, fullCard, taxCategories))
                    result.AddError($"SKU {sku}: Korgün yanıtında kdvRate bulunamadı; vergi kategorisi güncellenmedi.");
                if (!GetPrices(fullCard).Any(price => price.Amount > 0))
                    result.AddError($"SKU {sku}: GetAllInfo yanıtında pozitif fiyat bulunamadı; nopCommerce fiyatı 0 olarak kaydedildi.");
                if (isNew)
                    await _productService.InsertProductAsync(product);
                else
                    await _productService.UpdateProductAsync(product);

                if (settings.SyncVariants && await SyncVariantsAsync(product, fullCard, cancellationToken))
                {
                    product.ManageInventoryMethod = ManageInventoryMethod.ManageStockByAttributes;
                    product.AllowAddingOnlyExistingAttributeCombinations = true;
                    await _productService.UpdateProductAsync(product);
                }

                var seName = await _urlRecordService.ValidateSeNameAsync(product, null, product.Name, true);
                await _urlRecordService.SaveSlugAsync(product, seName, 0);

                if (settings.SyncCategory)
                {
                    var categoryName = ResolveCatalogName(GetText(fullCard, "categoryName"), korgunCategories);
                    var category = await FindOrCreateCategoryAsync(categoryName, categories, cancellationToken);
                    if (category is not null)
                    {
                        // Remove only the category previously recorded as Korgün-managed.
                        // nopCommerce and manually assigned category links remain untouched.
                        var oldKorgunCategoryId = previousImportedCategoryId;
                        if (oldKorgunCategoryId is null && !string.IsNullOrWhiteSpace(previousImportedCategoryName))
                        {
                            var oldKorgunCategoryName = ResolveCatalogName(previousImportedCategoryName, korgunCategories);
                            oldKorgunCategoryId = categories.FirstOrDefault(item => string.Equals(item.Name, oldKorgunCategoryName, StringComparison.OrdinalIgnoreCase))?.Id;
                        }

                        var productCategories = await _categoryService.GetProductCategoriesByProductIdAsync(product.Id, showHidden: true);
                        if (oldKorgunCategoryId is > 0 && oldKorgunCategoryId != category.Id)
                        {
                            foreach (var oldMapping in productCategories.Where(mapping => mapping.CategoryId == oldKorgunCategoryId.Value).ToList())
                                await _categoryService.DeleteProductCategoryAsync(oldMapping);
                        }

                        if (!productCategories.Any(mapping => mapping.CategoryId == category.Id))
                            await _categoryService.InsertProductCategoryAsync(new ProductCategory { ProductId = product.Id, CategoryId = category.Id });

                        SetStoredKorgunCategory(product, sku, category.Id);
                        await _productService.UpdateProductAsync(product);
                    }
                }

                if (settings.SyncManufacturer)
                {
                    var manufacturerName = ResolveCatalogName(FirstNonEmpty(GetText(fullCard, "maniifactureBrand"), GetText(fullCard, "manufacturerBrand")), korgunBrands);
                    var manufacturer = await FindOrCreateManufacturerAsync(manufacturerName, manufacturers, cancellationToken);
                    if (manufacturer is not null && !(await _manufacturerService.GetProductManufacturersByProductIdAsync(product.Id, showHidden: true)).Any(mapping => mapping.ManufacturerId == manufacturer.Id))
                        await _manufacturerService.InsertProductManufacturerAsync(new ProductManufacturer { ProductId = product.Id, ManufacturerId = manufacturer.Id });
                }

                var productNameAlreadyImported = existingKorgunNames.Contains(name);
                if (settings.SyncPictures && (!productNameAlreadyImported || isNew))
                    await ImportPicturesAsync(product, fullCard, cancellationToken, result);

                if (settings.SyncPictures)
                    existingKorgunNames.Add(name.Trim());

                if (isNew)
                    result.Created++;
                else
                    result.Updated++;
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception exception)
            {
                result.Failed++;
                result.AddError($"{GetText(stockCard, "stockId")}: {exception.Message}");
            }
            finally
            {
                result.Processed++;
                reportProgress?.Invoke(result.Processed, result.Total);
            }
        }

        return result;
    }

    private async Task<List<JsonNode>> GetAllStockCardsAsync(CancellationToken cancellationToken)
    {
        var result = new List<JsonNode>();
        var pageNumber = 1;
        var totalPages = int.MaxValue;
        while (pageNumber <= totalPages)
        {
            var response = await _apiClient.ExecuteAsync("GET /api/StockCards/GetAll", new Dictionary<string, string>
            {
                ["PageNumber"] = pageNumber.ToString(CultureInfo.InvariantCulture),
                ["PageSize"] = PageSize.ToString(CultureInfo.InvariantCulture),
                ["IsPaged"] = "true"
            }, cancellationToken: cancellationToken);
            if (GetNode(response, "succeeded") is JsonValue succeeded && succeeded.TryGetValue<bool>(out var ok) && !ok)
                throw new InvalidOperationException(GetText(response, "message") ?? "Korgün stok kartı listesi başarısız oldu.");

            var data = ExtractDataArray(response);
            if (data is null || data.Count == 0)
                break;
            result.AddRange(data.Where(item => item is not null).Select(item => item!.DeepClone()));
            if (GetNode(response, "totalPages") is JsonValue pages && pages.TryGetValue<int>(out var parsedPages) && parsedPages > 0)
                totalPages = parsedPages;
            else
                totalPages = data.Count < PageSize ? pageNumber : pageNumber + 1;
            pageNumber++;
        }

        return result;
    }

    private static void MapProductFields(Product product, JsonNode card, string name, string sku, KorgunSettings settings, bool isNew)
    {
        // nopCommerce rejects add-to-cart when OrderMaximumQuantity is 0.
        // Imported products should have a usable default, while preserving any positive admin limit.
        if (product.OrderMinimumQuantity <= 0)
            product.OrderMinimumQuantity = 1;
        if (product.OrderMaximumQuantity <= 0)
            product.OrderMaximumQuantity = 10000;

        // Keep the identifier fields mapped on creation so future imports can find the same product.
        if (isNew)
        {
            product.Name = name;
            product.Sku = sku;
        }
        else if (settings.SyncName)
            product.Name = name;

        if (settings.SyncDescriptions)
        {
            product.ShortDescription = GetText(card, "description") ?? string.Empty;
            product.FullDescription = BuildFullDescription(card);
        }
        product.AdminComment = $"{ImportMarker} StockId={sku}{Environment.NewLine}{BuildTechnicalData(card)}";
        if (isNew || settings.SyncDescriptions)
            product.MetaTitle = name;
        if (isNew || settings.SyncVariants)
        {
            product.Gtin = GetText(card, "eanID") ?? GetText(card, "eanCode") ?? string.Empty;
            product.ManufacturerPartNumber = GetText(card, "manifactureId") ?? GetText(card, "manufacturerId") ?? string.Empty;
        }
        if (isNew || settings.SyncPrice)
        {
            var prices = GetPrices(card).Where(price => price.Amount > 0).ToList();
            var discountedPrice = prices.FirstOrDefault(price => price.Description.Contains("INDIRIMLI", StringComparison.OrdinalIgnoreCase));
            var regularPrice = prices.FirstOrDefault(price => price.Description.Contains("SATIŞ", StringComparison.OrdinalIgnoreCase) || price.Description.Contains("SATIS", StringComparison.OrdinalIgnoreCase));
            product.Price = discountedPrice?.Amount ?? regularPrice?.Amount ?? prices.FirstOrDefault()?.Amount ?? 0;
            product.OldPrice = discountedPrice is not null && regularPrice is not null && regularPrice.Amount > discountedPrice.Amount
                ? regularPrice.Amount
                : 0;
        }
        if (isNew || settings.SyncStock)
        {
            product.StockQuantity = Math.Max(0, GetStockQuantity(card));
            product.ManageInventoryMethod = ManageInventoryMethod.ManageStock;
        }
        if (isNew || settings.SyncPublicationStatus)
            product.Published = string.Equals(GetText(card, "specialArea1")?.Trim(), "AKTIF", StringComparison.OrdinalIgnoreCase);
        product.UpdatedOnUtc = DateTime.UtcNow;
    }

    private static string BuildFullDescription(JsonNode card) => EncodeWithLineBreaks(GetText(card, "note") ?? string.Empty);

    private async Task<bool> SyncVatRateAsync(Product product, JsonNode card, IList<TaxCategory> taxCategories)
    {
        var rateNode = GetNode(card, "kdvRate");
        if (rateNode is null)
            return false;

        var rate = ParseDecimal(rateNode);
        if (rate < 0 || rate > 100)
            return false;

        var rateText = rate.ToString("0.##", CultureInfo.InvariantCulture);
        var categoryName = $"Korgün KDV %{rateText}";
        var taxCategory = taxCategories.FirstOrDefault(item => string.Equals(item.Name, categoryName, StringComparison.OrdinalIgnoreCase));
        if (taxCategory is null)
        {
            taxCategory = new TaxCategory { Name = categoryName, DisplayOrder = taxCategories.Count };
            await _taxCategoryService.InsertTaxCategoryAsync(taxCategory);
            taxCategories.Add(taxCategory);
        }

        product.TaxCategoryId = taxCategory.Id;

        // The built-in nopCommerce FixedOrByCountryStateZip provider reads this per-category key
        // when it is configured to use fixed rates. Country/state/ZIP mode requires explicit tax rows.
        var fixedRateSettingKey = $"Tax.TaxProvider.FixedOrByCountryStateZip.TaxCategoryId{taxCategory.Id}";
        var configuredRate = await _settingService.GetSettingByKeyAsync<decimal>(fixedRateSettingKey);
        if (configuredRate != rate)
            await _settingService.SetSettingAsync(fixedRateSettingKey, rate);
        return true;
    }

    private static void EnrichCardVatRate(JsonNode card, JsonNode listItem, JsonNode detailsResponse)
    {
        if (card is not JsonObject cardObject)
            return;

        var currentRate = FindNodeRecursive(card, "kdvRate");
        if (currentRate is not null && ParseDecimal(currentRate) > 0)
            return;

        var candidates = new[]
        {
            currentRate,
            FindNodeRecursive(detailsResponse, "kdvRate"),
            FindNodeRecursive(listItem, "kdvRate")
        }.Where(value => value is not null).ToList();
        var rate = candidates.FirstOrDefault(value => ParseDecimal(value) > 0) ?? candidates.FirstOrDefault();
        if (rate is not null)
            cardObject["kdvRate"] = rate.DeepClone();
    }

    private static JsonNode FindNodeRecursive(JsonNode node, string propertyName)
    {
        if (node is JsonObject obj)
        {
            foreach (var pair in obj)
                if (string.Equals(pair.Key, propertyName, StringComparison.OrdinalIgnoreCase) && pair.Value is not null)
                    return pair.Value;

            foreach (var pair in obj)
            {
                var nested = FindNodeRecursive(pair.Value, propertyName);
                if (nested is not null)
                    return nested;
            }
        }
        else if (node is JsonArray array)
        {
            foreach (var item in array)
            {
                var nested = FindNodeRecursive(item, propertyName);
                if (nested is not null)
                    return nested;
            }
        }

        return null;
    }

    private static int? GetStoredKorgunCategoryId(string adminComment)
    {
        const string marker = "KorgunCategoryId=";
        var markerIndex = adminComment?.IndexOf(marker, StringComparison.OrdinalIgnoreCase) ?? -1;
        if (markerIndex < 0)
            return null;
        var value = adminComment[(markerIndex + marker.Length)..].Split(' ', '\r', '\n')[0];
        return int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var categoryId) ? categoryId : null;
    }

    private static string GetStoredKorgunCategoryName(string adminComment)
    {
        var jsonStart = adminComment?.IndexOf('\n') ?? -1;
        if (jsonStart < 0 || jsonStart + 1 >= adminComment.Length)
            return null;
        try
        {
            return GetText(JsonNode.Parse(adminComment[(jsonStart + 1)..]), "categoryName");
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static void SetStoredKorgunCategory(Product product, string sku, int? categoryId)
    {
        var categoryMarker = categoryId is > 0 ? $" KorgunCategoryId={categoryId.Value}" : string.Empty;
        var jsonStart = product.AdminComment?.IndexOf('\n') ?? -1;
        var technicalData = jsonStart >= 0 ? product.AdminComment[(jsonStart + 1)..] : string.Empty;
        product.AdminComment = $"{ImportMarker} StockId={sku}{categoryMarker}{Environment.NewLine}{technicalData}";
    }

    private static string EncodeWithLineBreaks(string value) => HtmlEncoder.Default.Encode(value)
        .Replace("\r\n", "<br/>", StringComparison.Ordinal)
        .Replace("\n", "<br/>", StringComparison.Ordinal)
        .Replace("\r", "<br/>", StringComparison.Ordinal);

    private async Task EnrichCardPicturesAsync(string stockId, JsonNode card, CancellationToken cancellationToken, KorgunProductImportResult result)
    {
        if (card is not JsonObject cardObject)
            return;

        try
        {
            var response = await _apiClient.ExecuteAsync("GET /api/StockCards/GetAllPictures", new Dictionary<string, string>
            {
                ["StockId"] = stockId,
                ["PageNumber"] = "1",
                ["PageSize"] = "500",
                ["IsPaged"] = "false"
            }, cancellationToken: cancellationToken);
            if (GetNode(response, "succeeded") is JsonValue succeeded && succeeded.TryGetValue<bool>(out var ok) && !ok)
                throw new InvalidOperationException(GetText(response, "message") ?? "Korgün görsel listesi başarısız oldu.");

            var pictures = ExtractDataArray(response);
            if (pictures is null && GetNode(GetNode(response, "data"), "stockCardPicture") is JsonNode singlePicture)
                pictures = new JsonArray(singlePicture.DeepClone());
            if (pictures is not null)
            {
                var existing = GetNode(cardObject, "stockDetPictures") as JsonArray;
                var merged = existing?.DeepClone() as JsonArray ?? new JsonArray();
                foreach (var picture in pictures)
                {
                    if (picture is null)
                        continue;
                    AddUnique(merged, picture);
                    if (GetNode(picture, "stockDetPictures") is JsonArray detailPictures)
                        foreach (var detailPicture in detailPictures)
                            AddUnique(merged, detailPicture);
                }
                if (merged.Count > 0)
                    cardObject["stockDetPictures"] = merged;

                var imageUrls = GetNode(cardObject, "imageUrls") as JsonArray;
                imageUrls ??= new JsonArray();
                foreach (var picture in pictures)
                    if (picture is not null)
                        AddUnique(imageUrls, GetNode(picture, "stockPicture"));
                if (imageUrls.Count > 0)
                    cardObject["imageUrls"] = imageUrls;
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            result.AddError($"{stockId}: GetAllPictures servisi başarısız oldu ({exception.Message}).");
        }

        var barcodes = GetNode(cardObject, "stockBarcodeList") as JsonArray ?? GetNode(cardObject, "stockBarcodes") as JsonArray;
        if (barcodes is null)
            return;

        var barcodeImages = GetNode(cardObject, "imageUrlsByBarcode") as JsonArray ?? new JsonArray();
        foreach (var barcode in barcodes.Select(item => GetText(item, "barcode")).Where(value => !string.IsNullOrWhiteSpace(value)).Distinct(StringComparer.OrdinalIgnoreCase))
        {
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                var response = await _apiClient.ExecuteAsync("GET /api/StockCards/GetPictureByBarcode",
                    new Dictionary<string, string> { ["Barcode"] = barcode }, cancellationToken: cancellationToken);
                var picture = GetNode(response, "stockCardPicture") ?? GetNode(GetNode(response, "data"), "stockCardPicture");
                if (picture is null)
                    continue;

                var returnedStockId = FirstNonEmpty(GetText(picture, "stockId"), GetText(response, "stockId"));
                var returnedBarcode = FirstNonEmpty(GetText(picture, "barcode"), GetText(response, "barcode"));
                if ((!string.IsNullOrWhiteSpace(returnedStockId) && !string.Equals(returnedStockId, stockId, StringComparison.OrdinalIgnoreCase)) ||
                    (!string.IsNullOrWhiteSpace(returnedBarcode) && !string.Equals(returnedBarcode, barcode, StringComparison.OrdinalIgnoreCase)))
                {
                    result.AddError($"{stockId} / {barcode}: Korgün görsel yanıtındaki stok kodu veya barkod eşleşmedi; görsel atlandı.");
                    continue;
                }

                var details = GetNode(cardObject, "stockDetPictures") as JsonArray ?? new JsonArray();
                AddUnique(details, picture);
                var urls = new List<JsonNode>();
                AddCandidate(urls, GetNode(picture, "stockPicture"));
                AddCandidate(urls, GetNode(picture, "pictureLink"));
                AddCandidate(urls, GetNode(picture, "picture"));
                if (GetNode(picture, "stockDetPictures") is JsonArray detailPictures)
                    foreach (var detailPicture in detailPictures)
                    {
                        AddUnique(details, detailPicture);
                        AddCandidate(urls, GetNode(detailPicture, "stockPicture"));
                        AddCandidate(urls, GetNode(detailPicture, "pictureLink"));
                        AddCandidate(urls, GetNode(detailPicture, "picture"));
                    }
                cardObject["stockDetPictures"] = details;
                var imageUrls = GetNode(cardObject, "imageUrls") as JsonArray ?? new JsonArray();
                foreach (var url in urls)
                {
                    AddUnique(imageUrls, url);
                    AddBarcodeImageUrl(barcodeImages, barcode, url);
                }
                if (imageUrls.Count > 0)
                    cardObject["imageUrls"] = imageUrls;
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception exception)
            {
                result.AddError($"{stockId} / {barcode}: GetPictureByBarcode servisi başarısız oldu ({exception.Message}).");
            }
        }

        if (barcodeImages.Count > 0)
            cardObject["imageUrlsByBarcode"] = barcodeImages;
    }

    private static void AddBarcodeImageUrl(JsonArray target, string barcode, JsonNode url)
    {
        if (url is JsonObject imageObject)
            url = GetNode(imageObject, "url") ?? GetNode(imageObject, "pictureLink") ?? GetNode(imageObject, "stockPicture") ?? GetNode(imageObject, "picture");
        if (url is null || string.IsNullOrWhiteSpace(url.ToString()))
            return;

        AddUnique(target, new JsonObject
        {
            ["barcode"] = barcode,
            ["url"] = url.DeepClone()
        });
    }

    private static void AddUnique(JsonArray target, JsonNode value)
    {
        if (value is null || value is JsonValue && string.IsNullOrWhiteSpace(value.ToString()))
            return;
        var key = value.ToJsonString();
        if (!target.Any(item => string.Equals(item?.ToJsonString(), key, StringComparison.OrdinalIgnoreCase)))
            target.Add(value.DeepClone());
    }

    private async Task<IReadOnlyList<KorgunCatalogItem>> GetConfiguredCatalogItemsAsync(string operation, CancellationToken cancellationToken, KorgunProductImportResult result)
    {
        try
        {
            var response = await _apiClient.ExecuteAsync(operation, new Dictionary<string, string>
            {
                ["PageNumber"] = "1",
                ["PageSize"] = "500",
                ["IsPaged"] = "false"
            }, cancellationToken: cancellationToken);
            return ExtractCatalogItems(response).DistinctBy(item => (item.Name, item.Code), StringTupleComparer.OrdinalIgnoreCase).ToArray();
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            result.AddError($"{operation}: Korgün kategori/marka listesi alınamadı ({exception.Message}).");
            return Array.Empty<KorgunCatalogItem>();
        }
    }

    private static IEnumerable<KorgunCatalogItem> ExtractCatalogItems(JsonNode node)
    {
        if (node is JsonArray array)
        {
            foreach (var item in array)
                foreach (var nested in ExtractCatalogItems(item))
                    yield return nested;
            yield break;
        }

        if (node is not JsonObject obj)
            yield break;

        var name = FirstNonEmpty(GetText(obj, "name"), GetText(obj, "categoryName"), GetText(obj, "brandName"));
        var code = FirstNonEmpty(GetText(obj, "korgunKod"), GetText(obj, "code"), GetText(obj, "id"));
        if (!string.IsNullOrWhiteSpace(name))
            yield return new KorgunCatalogItem(name, code);

        foreach (var property in obj)
        {
            if (property.Value is JsonObject or JsonArray)
                foreach (var nested in ExtractCatalogItems(property.Value))
                    yield return nested;
        }
    }

    private static string ResolveCatalogName(string sourceValue, IReadOnlyList<KorgunCatalogItem> catalog)
    {
        if (string.IsNullOrWhiteSpace(sourceValue))
            return catalog.Count == 1 ? catalog[0].Name : null;
        return catalog.FirstOrDefault(item => string.Equals(item.Name, sourceValue, StringComparison.OrdinalIgnoreCase) ||
            !string.IsNullOrWhiteSpace(item.Code) && string.Equals(item.Code, sourceValue, StringComparison.OrdinalIgnoreCase))?.Name ?? sourceValue;
    }

    private async Task<IReadOnlyDictionary<string, List<JsonNode>>> GetBarcodeNameLookupAsync(CancellationToken cancellationToken, KorgunProductImportResult result)
    {
        try
        {
            var response = await _apiClient.ExecuteAsync("GET /api/StockCards/GetProductBarcodesWithName", cancellationToken: cancellationToken);
            var items = GetNode(response, "stokBarCodes") as JsonArray ??
                GetNode(GetNode(response, "data"), "stokBarCodes") as JsonArray;
            return items?.Where(item => !string.IsNullOrWhiteSpace(GetText(item, "stockId")))
                .GroupBy(item => GetText(item, "stockId"), StringComparer.OrdinalIgnoreCase)
                .ToDictionary(group => group.Key, group => group.Select(item => item.DeepClone()).ToList(), StringComparer.OrdinalIgnoreCase)
                ?? new Dictionary<string, List<JsonNode>>(StringComparer.OrdinalIgnoreCase);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            result.AddError($"GetProductBarcodesWithName servisi başarısız oldu ({exception.Message}).");
            return new Dictionary<string, List<JsonNode>>(StringComparer.OrdinalIgnoreCase);
        }
    }

    private static void EnrichCardBarcodes(JsonNode card, string stockId, IReadOnlyDictionary<string, List<JsonNode>> barcodeNames)
    {
        if (card is not JsonObject cardObject || !barcodeNames.TryGetValue(stockId, out var knownBarcodes))
            return;

        if (string.IsNullOrWhiteSpace(GetText(card, "eanID")))
        {
            var firstBarcode = knownBarcodes.Select(item => GetText(item, "barcode")).FirstOrDefault(value => !string.IsNullOrWhiteSpace(value));
            if (!string.IsNullOrWhiteSpace(firstBarcode))
                cardObject["eanID"] = firstBarcode;
        }
        if (string.IsNullOrWhiteSpace(GetText(card, "productName")))
        {
            var productName = knownBarcodes.Select(item => GetText(item, "productName")).FirstOrDefault(value => !string.IsNullOrWhiteSpace(value));
            if (!string.IsNullOrWhiteSpace(productName))
                cardObject["productName"] = productName;
        }

        var barcodes = GetNode(cardObject, "stockBarcodeList") as JsonArray ?? GetNode(cardObject, "stockBarcodes") as JsonArray;
        barcodes ??= new JsonArray();
        var knownValues = new HashSet<string>(barcodes.Select(item => GetText(item, "barcode")).Where(value => !string.IsNullOrWhiteSpace(value)), StringComparer.OrdinalIgnoreCase);
        foreach (var item in knownBarcodes)
        {
            var barcode = GetText(item, "barcode");
            if (!string.IsNullOrWhiteSpace(barcode) && knownValues.Add(barcode))
                barcodes.Add(new JsonObject { ["stockId"] = stockId, ["barcode"] = barcode });
        }
        if (barcodes.Count > 0)
            cardObject["stockBarcodeList"] = barcodes;
    }

    private async Task<Category> FindOrCreateCategoryAsync(string name, IList<Category> cache, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(name))
            return null;
        var existing = cache.FirstOrDefault(item => string.Equals(item.Name, name.Trim(), StringComparison.OrdinalIgnoreCase));
        if (existing is not null)
            return existing;

        cancellationToken.ThrowIfCancellationRequested();
        var category = new Category { Name = name.Trim(), Published = false, DisplayOrder = 0 };
        await _categoryService.InsertCategoryAsync(category);
        var slug = await _urlRecordService.ValidateSeNameAsync(category, null, category.Name, true);
        await _urlRecordService.SaveSlugAsync(category, slug, 0);
        cache.Add(category);
        return category;
    }

    private async Task<Manufacturer> FindOrCreateManufacturerAsync(string name, IList<Manufacturer> cache, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(name))
            return null;
        var existing = cache.FirstOrDefault(item => string.Equals(item.Name, name.Trim(), StringComparison.OrdinalIgnoreCase));
        if (existing is not null)
            return existing;

        cancellationToken.ThrowIfCancellationRequested();
        var manufacturer = new Manufacturer { Name = name.Trim(), Published = false, DisplayOrder = 0 };
        await _manufacturerService.InsertManufacturerAsync(manufacturer);
        var slug = await _urlRecordService.ValidateSeNameAsync(manufacturer, null, manufacturer.Name, true);
        await _urlRecordService.SaveSlugAsync(manufacturer, slug, 0);
        cache.Add(manufacturer);
        return manufacturer;
    }

    private async Task<bool> SyncVariantsAsync(Product product, JsonNode card, CancellationToken cancellationToken)
    {
        var barcodes = GetNode(card, "stockBarcodeList") as JsonArray ?? GetNode(card, "stockBarcodes") as JsonArray;
        if (barcodes is null || barcodes.Count == 0)
            return false;

        var variants = barcodes.Select(barcode => new
        {
            Barcode = barcode,
            Size = FirstNonEmpty(GetText(GetNode(barcode, "productSize"), "size"), GetText(GetNode(barcode, "productSize"), "sizeId"), GetText(barcode, "sizeId")),
            Color = FirstNonEmpty(GetText(GetNode(barcode, "productColor"), "description"), GetText(barcode, "colorId"))
        }).Where(variant => !string.IsNullOrWhiteSpace(variant.Size) || !string.IsNullOrWhiteSpace(variant.Color)).ToList();
        if (variants.Count == 0)
            return false;

        cancellationToken.ThrowIfCancellationRequested();
        var sizeAttribute = await GetOrCreateAttributeAsync("Korgün Beden");
        var colorAttribute = await GetOrCreateAttributeAsync("Korgün Renk");
        var mappings = await _productAttributeService.GetProductAttributeMappingsByProductIdAsync(product.Id);
        var sizeMapping = await GetOrCreateMappingAsync(product, sizeAttribute, mappings, 0);
        var colorMapping = await GetOrCreateMappingAsync(product, colorAttribute, mappings, 1);
        sizeMapping.IsRequired = variants.All(variant => !string.IsNullOrWhiteSpace(variant.Size));
        colorMapping.IsRequired = variants.All(variant => !string.IsNullOrWhiteSpace(variant.Color));
        await _productAttributeService.UpdateProductAttributeMappingAsync(sizeMapping);
        await _productAttributeService.UpdateProductAttributeMappingAsync(colorMapping);

        var sizeValues = await GetOrCreateValuesAsync(sizeMapping,
            variants.Select(variant => variant.Size).Where(value => !string.IsNullOrWhiteSpace(value)).Concat(new[] { "36", "37", "38", "39", "40" }));
        var colorValues = await GetOrCreateValuesAsync(colorMapping, variants.Select(variant => variant.Color).Where(value => !string.IsNullOrWhiteSpace(value)));
        var inStockSizes = variants.Where(variant => GetBarcodeQuantity(variant.Barcode) > 0)
            .Select(variant => variant.Size).ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var size in new[] { "36", "37", "38", "39", "40" })
        {
            var value = sizeValues[size];
            var displayName = inStockSizes.Contains(size) ? size : $"{size} (Stokta yok)";
            if (value.Name != displayName)
            {
                value.Name = displayName;
                await _productAttributeService.UpdateProductAttributeValueAsync(value);
            }
        }
        var desired = new Dictionary<string, ProductAttributeCombination>(StringComparer.Ordinal);
        foreach (var variant in variants)
        {
            var attributesXml = string.Empty;
            if (sizeValues.TryGetValue(variant.Size, out var sizeValue))
                attributesXml = _productAttributeParser.AddProductAttribute(attributesXml, sizeMapping, sizeValue.Id.ToString(CultureInfo.InvariantCulture));
            if (colorValues.TryGetValue(variant.Color, out var colorValue))
                attributesXml = _productAttributeParser.AddProductAttribute(attributesXml, colorMapping, colorValue.Id.ToString(CultureInfo.InvariantCulture));
            if (string.IsNullOrWhiteSpace(attributesXml))
                continue;

            var barcode = GetText(variant.Barcode, "barcode");
            var combination = new ProductAttributeCombination
            {
                ProductId = product.Id,
                AttributesXml = attributesXml,
                Sku = barcode ?? string.Empty,
                Gtin = barcode ?? string.Empty,
                StockQuantity = (int)Math.Clamp(GetBarcodeQuantity(variant.Barcode), 0, int.MaxValue)
            };
            desired[attributesXml] = combination;
        }

        // Keep the common shoe-size range selectable even when Korgün has no barcode row for a size.
        var availableColors = variants.Select(variant => variant.Color).Where(value => !string.IsNullOrWhiteSpace(value))
            .Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        foreach (var size in new[] { "36", "37", "38", "39", "40" })
        {
            var colors = availableColors.Count > 0 ? availableColors : new List<string> { string.Empty };
            foreach (var color in colors)
            {
                var attributesXml = _productAttributeParser.AddProductAttribute(string.Empty, sizeMapping,
                    sizeValues[size].Id.ToString(CultureInfo.InvariantCulture));
                if (!string.IsNullOrWhiteSpace(color) && colorValues.TryGetValue(color, out var colorValue))
                    attributesXml = _productAttributeParser.AddProductAttribute(attributesXml, colorMapping,
                        colorValue.Id.ToString(CultureInfo.InvariantCulture));
                if (!desired.ContainsKey(attributesXml))
                    desired[attributesXml] = new ProductAttributeCombination { ProductId = product.Id, AttributesXml = attributesXml, StockQuantity = 0 };
            }
        }

        var existingCombinations = await _productAttributeService.GetAllProductAttributeCombinationsAsync(product.Id);
        foreach (var (attributesXml, combination) in desired)
        {
            var existing = existingCombinations.FirstOrDefault(item => item.AttributesXml == attributesXml);
            if (existing is null)
                await _productAttributeService.InsertProductAttributeCombinationAsync(combination);
            else
            {
                existing.StockQuantity = combination.StockQuantity;
                existing.Sku = combination.Sku;
                existing.Gtin = combination.Gtin;
                await _productAttributeService.UpdateProductAttributeCombinationAsync(existing);
                existingCombinations.Remove(existing);
            }
        }
        foreach (var stale in existingCombinations)
            await _productAttributeService.DeleteProductAttributeCombinationAsync(stale);

        return desired.Count > 0;
    }

    private async Task<ProductAttribute> GetOrCreateAttributeAsync(string name)
    {
        var attributes = await _productAttributeService.GetAllProductAttributesAsync(name);
        var attribute = attributes.FirstOrDefault(item => string.Equals(item.Name, name, StringComparison.OrdinalIgnoreCase));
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
            return mapping;
        mapping = new ProductAttributeMapping
        {
            ProductId = product.Id,
            ProductAttributeId = attribute.Id,
            AttributeControlType = AttributeControlType.DropdownList,
            IsRequired = true,
            DisplayOrder = displayOrder
        };
        await _productAttributeService.InsertProductAttributeMappingAsync(mapping);
        mappings.Add(mapping);
        return mapping;
    }

    private async Task<Dictionary<string, ProductAttributeValue>> GetOrCreateValuesAsync(ProductAttributeMapping mapping, IEnumerable<string> values)
    {
        var existing = await _productAttributeService.GetProductAttributeValuesAsync(mapping.Id);
        static string NormalizeName(string name) => name.EndsWith(" (Stokta yok)", StringComparison.OrdinalIgnoreCase)
            ? name[..^" (Stokta yok)".Length]
            : name;

        var result = existing.GroupBy(value => NormalizeName(value.Name), StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => group.First(), StringComparer.OrdinalIgnoreCase);
        foreach (var name in values.Select(value => value.Trim()).Where(value => !string.IsNullOrWhiteSpace(value)).Distinct(StringComparer.OrdinalIgnoreCase))
        {
            if (result.ContainsKey(name))
                continue;
            var value = new ProductAttributeValue
            {
                ProductAttributeMappingId = mapping.Id,
                AttributeValueType = AttributeValueType.Simple,
                Name = name,
                DisplayOrder = result.Count
            };
            await _productAttributeService.InsertProductAttributeValueAsync(value);
            result[name] = value;
        }
        return result;
    }

    private async Task ImportPicturesAsync(Product product, JsonNode card, CancellationToken cancellationToken, KorgunProductImportResult result)
    {
        var settings = await _settingService.LoadSettingAsync<KorgunSettings>();
        if (!Uri.TryCreate(settings.BaseUrl, UriKind.Absolute, out var apiUri))
            return;
        var imageCandidates = new List<JsonNode>();
        AddCandidate(imageCandidates, GetNode(card, "stockPicture"));
        if (GetNode(card, "stockDetPictures") is JsonArray pictures)
            foreach (var picture in pictures)
            {
                AddCandidate(imageCandidates, GetNode(picture, "stockPicture"));
                AddCandidate(imageCandidates, GetNode(picture, "pictureLink"));
                AddCandidate(imageCandidates, GetNode(picture, "picture"));
            }
        if (GetNode(card, "imageUrls") is JsonArray urls)
            foreach (var url in urls)
                AddCandidate(imageCandidates, url is JsonObject ? GetNode(url, "url") ?? GetNode(url, "pictureLink") : url);
        if (GetNode(card, "imageUrlsByStockId") is JsonArray stockUrls)
            foreach (var url in stockUrls)
                AddCandidate(imageCandidates, url is JsonObject ? GetNode(url, "url") ?? GetNode(url, "pictureLink") : url);

        var barcodeByImageUrl = new Dictionary<string, HashSet<string>>(StringComparer.OrdinalIgnoreCase);
        if (GetNode(card, "imageUrlsByBarcode") is JsonArray barcodeUrls)
        {
            foreach (var item in barcodeUrls)
            {
                var barcode = GetText(item, "barcode")?.Trim();
                var url = GetNode(item, "url") ?? GetNode(item, "pictureLink") ?? GetNode(item, "stockPicture");
                if (string.IsNullOrWhiteSpace(barcode) || url is null || string.IsNullOrWhiteSpace(url.ToString()))
                    continue;
                AddCandidate(imageCandidates, url);
                if (!barcodeByImageUrl.TryGetValue(url.ToString(), out var mappedBarcodes))
                    barcodeByImageUrl[url.ToString()] = mappedBarcodes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                mappedBarcodes.Add(barcode);
            }
        }

        var seenCandidates = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var existingPicturesByHash = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var pictureIdsByBarcode = new Dictionary<string, HashSet<int>>(StringComparer.OrdinalIgnoreCase);
        var stockBarcodes = GetNode(card, "stockBarcodeList") as JsonArray ?? GetNode(card, "stockBarcodes") as JsonArray;
        if (stockBarcodes is not null)
            foreach (var barcode in stockBarcodes.Select(item => GetText(item, "barcode")).Where(value => !string.IsNullOrWhiteSpace(value)))
                pictureIdsByBarcode.TryAdd(barcode, new HashSet<int>());
        foreach (var existingPicture in await _productService.GetProductPicturesByProductIdAsync(product.Id))
        {
            var binary = await _pictureService.GetPictureBinaryByPictureIdAsync(existingPicture.PictureId);
            if (binary?.BinaryData is { Length: > 0 } bytes)
                existingPicturesByHash.TryAdd(Convert.ToHexString(SHA256.HashData(bytes)), existingPicture.PictureId);
        }
        var displayOrder = 0;
        foreach (var candidate in imageCandidates)
        {
            var value = candidate?.ToString()?.Trim();
            if (string.IsNullOrWhiteSpace(value) || !seenCandidates.Add(value))
                continue;
            try
            {
                string cdnUrl = null;
                if (settings.UseCdnPictures && TryResolveImageUri(value, apiUri, settings.CdnImageSourceUrl, out var sourceImageUri))
                {
                    var fileName = Uri.UnescapeDataString(sourceImageUri.AbsolutePath.Split('/').LastOrDefault() ?? string.Empty);
                    var candidateCdnUrl = string.IsNullOrWhiteSpace(fileName)
                        ? null
                        : $"{settings.CdnBaseUrl.TrimEnd('/')}/resim/{Uri.EscapeDataString(settings.CdnCompanyName)}/{Uri.EscapeDataString(fileName)}";
                    try
                    {
                        await EnsureCdnCompanyAsync(settings, cancellationToken);
                        cdnUrl = candidateCdnUrl;
                    }
                    catch (Exception exception) when (exception is not OperationCanceledException)
                    {
                        if (!string.IsNullOrWhiteSpace(candidateCdnUrl) && await CdnFileExistsAsync(candidateCdnUrl, cancellationToken))
                            cdnUrl = candidateCdnUrl;
                        else
                            result.AddError($"{product.Sku}: CDN eşitlemesi başarısız oldu, yerel görsel kullanılacak ({exception.Message}).");
                    }
                }

                var (bytes, mimeType) = await ReadImageAsync(value, apiUri, settings.CdnImageSourceUrl, cancellationToken);
                if (bytes is null || bytes.Length == 0)
                    continue;
                var contentHash = Convert.ToHexString(SHA256.HashData(bytes));
                if (existingPicturesByHash.TryGetValue(contentHash, out var existingPictureId))
                {
                    var existingPicture = await _pictureService.GetPictureByIdAsync(existingPictureId);
                    var desiredTitle = !string.IsNullOrWhiteSpace(cdnUrl)
                        ? CdnPictureTitlePrefix + cdnUrl
                        : ImportedLocalPictureTitlePrefix + product.Name;
                    if (existingPicture is not null && !string.Equals(existingPicture.TitleAttribute, desiredTitle, StringComparison.Ordinal))
                    {
                        var existingBinary = await _pictureService.GetPictureBinaryByPictureIdAsync(existingPictureId);
                        if (existingPicture is not null && existingBinary?.BinaryData is { Length: > 0 } oldBytes)
                            await _pictureService.UpdatePictureAsync(existingPictureId, oldBytes, existingPicture.MimeType,
                                existingPicture.SeoFilename, existingPicture.AltAttribute, desiredTitle, false, false);
                    }
                    AddPictureIdsForBarcodes(pictureIdsByBarcode, barcodeByImageUrl, value, existingPictureId);
                    displayOrder++;
                    continue;
                }
                var picture = await _pictureService.InsertPictureAsync(bytes, mimeType,
                    await _pictureService.GetPictureSeNameAsync(product.Name), product.Name,
                    string.IsNullOrWhiteSpace(cdnUrl) ? ImportedLocalPictureTitlePrefix + product.Name : CdnPictureTitlePrefix + cdnUrl);
                await _productService.InsertProductPictureAsync(new ProductPicture
                {
                    ProductId = product.Id,
                    PictureId = picture.Id,
                    DisplayOrder = displayOrder++
                });
                existingPicturesByHash[contentHash] = picture.Id;
                AddPictureIdsForBarcodes(pictureIdsByBarcode, barcodeByImageUrl, value, picture.Id);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                result.AddError($"{product.Sku}: görsel eklenemedi ({exception.Message}).");
            }
        }

        if (displayOrder == 0 && !(await _productService.GetProductPicturesByProductIdAsync(product.Id)).Any())
            result.AddError($"SKU {product.Sku}: Korgün'den kullanılabilir görsel alınamadı. ImportStatus hata ayrıntılarını ve GetAllPictures/GetPictureByBarcode yanıtını kontrol edin.");

        await SyncCombinationPicturesAsync(product, pictureIdsByBarcode, cancellationToken);
    }

    private static void AddPictureIdsForBarcodes(IDictionary<string, HashSet<int>> pictureIdsByBarcode,
        IReadOnlyDictionary<string, HashSet<string>> barcodeByImageUrl, string imageUrl, int pictureId)
    {
        if (!barcodeByImageUrl.TryGetValue(imageUrl, out var barcodes))
            return;
        foreach (var barcode in barcodes)
        {
            if (!pictureIdsByBarcode.TryGetValue(barcode, out var pictureIds))
                pictureIdsByBarcode[barcode] = pictureIds = new HashSet<int>();
            pictureIds.Add(pictureId);
        }
    }

    private async Task SyncCombinationPicturesAsync(Product product,
        IReadOnlyDictionary<string, HashSet<int>> pictureIdsByBarcode, CancellationToken cancellationToken)
    {
        if (pictureIdsByBarcode.Count == 0)
            return;

        var combinations = await _productAttributeService.GetAllProductAttributeCombinationsAsync(product.Id);
        foreach (var (barcode, pictureIds) in pictureIdsByBarcode)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var matching = combinations.Where(combination =>
                string.Equals(combination.Gtin, barcode, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(combination.Sku, barcode, StringComparison.OrdinalIgnoreCase));
            foreach (var combination in matching)
            {
                var currentPictures = await _productAttributeService.GetProductAttributeCombinationPicturesAsync(combination.Id);
                var expectedPictureIds = pictureIds.ToHashSet();
                foreach (var current in currentPictures)
                {
                    if (expectedPictureIds.Contains(current.PictureId))
                        continue;
                    var picture = await _pictureService.GetPictureByIdAsync(current.PictureId);
                    if (picture?.TitleAttribute?.StartsWith(CdnPictureTitlePrefix, StringComparison.Ordinal) == true ||
                        picture?.TitleAttribute?.StartsWith(ImportedLocalPictureTitlePrefix, StringComparison.Ordinal) == true)
                        await _productAttributeService.DeleteProductAttributeCombinationPictureAsync(current);
                }
                foreach (var pictureId in pictureIds)
                {
                    if (currentPictures.Any(picture => picture.PictureId == pictureId))
                        continue;
                    await _productAttributeService.InsertProductAttributeCombinationPictureAsync(new ProductAttributeCombinationPicture
                    {
                        ProductAttributeCombinationId = combination.Id,
                        PictureId = pictureId
                    });
                }
            }
        }
    }

    private async Task EnsureCdnCompanyAsync(KorgunSettings settings, CancellationToken cancellationToken)
    {
        if (!Uri.TryCreate(settings.CdnImageSourceUrl, UriKind.Absolute, out var sourceDirectoryUri) ||
            (sourceDirectoryUri.Scheme != Uri.UriSchemeHttp && sourceDirectoryUri.Scheme != Uri.UriSchemeHttps))
            throw new InvalidOperationException("Korgün resim kaynak klasörü ayarlanmamış veya geçerli bir HTTP(S) adresi değil. Görsel yerel kaydedilecek.");
        var sourceDirectory = sourceDirectoryUri.ToString().TrimEnd('/');
        if (settings.CdnCompanyCreated)
        {
            return;
        }
        if (string.IsNullOrWhiteSpace(settings.CdnCompanyName) ||
            !Uri.TryCreate(settings.CdnBaseUrl, UriKind.Absolute, out var cdnBaseUri))
            return;

        using var content = new StringContent(JsonSerializer.Serialize(new
        {
            Name = settings.CdnCompanyName,
            ImageSourceURL = sourceDirectory,
            ValidationKey = CdnValidationKey
        }), System.Text.Encoding.UTF8, "application/json");
        using var response = await _imageClient.PostAsync(new Uri(cdnBaseUri, "/Company/Create"), content, cancellationToken);
        if (!response.IsSuccessStatusCode)
            throw new InvalidOperationException($"CDN Company/Create yanıtı {(int)response.StatusCode}: {await response.Content.ReadAsStringAsync(cancellationToken)}");

        settings.CdnCompanyCreated = true;
        settings.CdnImageSourceUrl = sourceDirectory;
        await _settingService.SaveSettingAsync(settings);
    }

    private async Task<bool> CdnFileExistsAsync(string cdnUrl, CancellationToken cancellationToken)
    {
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Head, cdnUrl);
            using var response = await _imageClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
            return response.IsSuccessStatusCode;
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            return false;
        }
    }

    private static bool TryResolveImageUri(string value, Uri apiUri, string imageSourceUrl, out Uri imageUri)
    {
        imageUri = null;
        if (value.StartsWith("data:image/", StringComparison.OrdinalIgnoreCase) || LooksLikeBase64(value))
            return false;
        if (Uri.TryCreate(imageSourceUrl, UriKind.Absolute, out var imageSourceUri) &&
            (imageSourceUri.Scheme == Uri.UriSchemeHttp || imageSourceUri.Scheme == Uri.UriSchemeHttps))
        {
            var fileName = GetImageFileName(value);
            var sourceFolderUri = new Uri(imageSourceUri.ToString().TrimEnd('/') + "/", UriKind.Absolute);
            return !string.IsNullOrWhiteSpace(fileName) &&
                Uri.TryCreate(sourceFolderUri, Uri.EscapeDataString(fileName), out imageUri);
        }
        if (!Uri.TryCreate(value, UriKind.Absolute, out imageUri) && !Uri.TryCreate(apiUri, value, out imageUri))
            return false;
        return (imageUri.Scheme == Uri.UriSchemeHttp || imageUri.Scheme == Uri.UriSchemeHttps) &&
            !string.IsNullOrWhiteSpace(imageUri.AbsolutePath.Split('/').LastOrDefault());
    }

    private static string GetImageFileName(string value)
    {
        if (Uri.TryCreate(value, UriKind.Absolute, out var absoluteUri))
            return Uri.UnescapeDataString(absoluteUri.AbsolutePath.Split('/').LastOrDefault() ?? string.Empty);
        var path = value.Split('?', '#')[0].Replace('\\', '/');
        return Uri.UnescapeDataString(path.Split('/').LastOrDefault() ?? string.Empty);
    }

    private async Task<(byte[] Bytes, string MimeType)> ReadImageAsync(string value, Uri apiUri, string imageSourceUrl, CancellationToken cancellationToken)
    {
        if (value.StartsWith("data:image/", StringComparison.OrdinalIgnoreCase))
        {
            var comma = value.IndexOf(',');
            if (comma < 0 || !value[..comma].Contains(";base64", StringComparison.OrdinalIgnoreCase))
                return (null, null);
            var mimeType = value[5..value.IndexOf(';')].ToLowerInvariant();
            if (!IsSupportedImageType(mimeType))
                return (null, null);
            var bytes = Convert.FromBase64String(value[(comma + 1)..]);
            return bytes.Length <= MaxImageBytes ? (bytes, mimeType) : (null, null);
        }

        if (LooksLikeBase64(value))
        {
            var bytes = Convert.FromBase64String(value);
            if (bytes.Length <= MaxImageBytes)
                return (bytes, DetectImageMimeType(bytes));
        }

        if (!TryResolveImageUri(value, apiUri, imageSourceUrl, out var imageUri))
            return (null, null);

        var sameHost = string.Equals(imageUri.Authority, apiUri.Authority, StringComparison.OrdinalIgnoreCase);
        if (imageUri.Scheme != Uri.UriSchemeHttp && imageUri.Scheme != Uri.UriSchemeHttps)
            return (null, null);
        if (sameHost)
        {
            var (bytes, mimeType) = await _apiClient.DownloadImageAsync(imageUri, MaxImageBytes, cancellationToken);
            return IsSupportedImageType(mimeType) ? (bytes, mimeType) : (null, null);
        }

        var configuredSourceHost = Uri.TryCreate(imageSourceUrl, UriKind.Absolute, out var configuredSourceUri) &&
            string.Equals(configuredSourceUri.Authority, imageUri.Authority, StringComparison.OrdinalIgnoreCase);
        if (configuredSourceHost || IsPublicImageHost(imageUri.Host))
        {
            using var response = await _imageClient.GetAsync(imageUri, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
            response.EnsureSuccessStatusCode();
            var mimeType = response.Content.Headers.ContentType?.MediaType?.ToLowerInvariant();
            if (!IsSupportedImageType(mimeType) || response.Content.Headers.ContentLength > MaxImageBytes)
                return (null, null);
            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            using var buffer = new MemoryStream();
            var chunk = new byte[81920];
            int read;
            while ((read = await stream.ReadAsync(chunk, cancellationToken)) > 0)
            {
                if (buffer.Length + read > MaxImageBytes)
                    return (null, null);
                await buffer.WriteAsync(chunk.AsMemory(0, read), cancellationToken);
            }
            return (buffer.ToArray(), mimeType);
        }

        return (null, null);
    }

    private static bool IsPublicImageHost(string host)
    {
        if (string.IsNullOrWhiteSpace(host) || host.Equals("localhost", StringComparison.OrdinalIgnoreCase) ||
            new[] { ".local", ".localhost", ".internal", ".test" }.Any(suffix => host.EndsWith(suffix, StringComparison.OrdinalIgnoreCase)))
            return false;
        if (!IPAddress.TryParse(host, out var address))
            return true;

        if (address.IsIPv4MappedToIPv6)
            address = address.MapToIPv4();
        if (IPAddress.IsLoopback(address) || address.IsIPv6LinkLocal || address.IsIPv6Multicast || address.IsIPv6SiteLocal)
            return false;
        if (address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetworkV6)
            return (address.GetAddressBytes()[0] & 0xFE) != 0xFC;

        var bytes = address.GetAddressBytes();
        return !(bytes[0] == 10 || bytes[0] == 127 || bytes[0] == 0 ||
            bytes[0] == 169 && bytes[1] == 254 ||
            bytes[0] == 172 && bytes[1] is >= 16 and <= 31 ||
            bytes[0] == 192 && bytes[1] == 168 ||
            bytes[0] == 100 && bytes[1] is >= 64 and <= 127 ||
            bytes[0] >= 224);
    }

    private static string BuildTechnicalData(JsonNode card)
    {
        if (card is JsonObject rawCard)
        {
            var rawDetails = (JsonObject)rawCard.DeepClone();
            foreach (var mediaField in new[] { "stockPicture", "stockDetPictures", "imageUrls", "imageUrlsByStockId", "imageUrlsByBarcode" })
                rawDetails.Remove(mediaField);
            return rawDetails.ToJsonString(new JsonSerializerOptions { WriteIndented = true });
        }
        return card?.ToJsonString(new JsonSerializerOptions { WriteIndented = true }) ?? string.Empty;
    }

    private static IEnumerable<KorgunPrice> GetPrices(JsonNode card)
    {
        var prices = GetNode(card, "salesPricesList") as JsonArray ?? GetNode(card, "salesPrices") as JsonArray;
        if (prices is null)
            return Array.Empty<KorgunPrice>();
        return prices.Select(price => new KorgunPrice(ParseDecimal(GetNode(price, "price")), GetText(price, "description") ?? GetText(price, "type") ?? "", GetText(price, "currency") ?? ""))
            .Where(price => price.Amount >= 0);
    }

    private static int GetStockQuantity(JsonNode card)
    {
        var barcodes = GetNode(card, "stockBarcodeList") as JsonArray ?? GetNode(card, "stockBarcodes") as JsonArray;
        if (barcodes is null)
            return 0;
        var quantity = barcodes.Sum(GetBarcodeQuantity);
        return (int)Math.Clamp(quantity, 0, int.MaxValue);
    }

    private static decimal GetBarcodeQuantity(JsonNode barcode)
    {
        return Math.Max(0, ParseDecimal(GetNode(barcode, "quantity")));
    }

    private static JsonNode ExtractStockCard(JsonNode response)
    {
        var card = GetNode(response, "stockCard") ?? GetNode(GetNode(response, "data"), "stockCard");
        if (card is not null)
            return card;

        var data = GetNode(response, "data");
        return GetNode(data, "stockId") is not null ? data : null;
    }

    private static JsonArray ExtractDataArray(JsonNode response)
    {
        if (response is JsonArray directArray)
            return directArray;
        var data = GetNode(response, "data");
        if (data is JsonArray directData)
            return directData;
        return GetNode(data, "data") as JsonArray ?? GetNode(response, "stokBarCodes") as JsonArray;
    }

    private static bool IsPassive(JsonNode card)
    {
        var value = GetText(card, "passive")?.Trim();
        return value is not null && new[] { "1", "true", "yes", "y", "e", "evet" }.Contains(value, StringComparer.OrdinalIgnoreCase);
    }

    private static void AddCandidate(ICollection<JsonNode> output, JsonNode value)
    {
        if (value is not null)
            output.Add(value.DeepClone());
    }

    private static string GetText(JsonNode node, string property) => GetNode(node, property)?.ToString();
    private static JsonNode GetNode(JsonNode node, string property)
    {
        if (node is not JsonObject obj)
            return null;
        foreach (var pair in obj)
            if (string.Equals(pair.Key, property, StringComparison.OrdinalIgnoreCase))
                return pair.Value;
        return null;
    }
    private static decimal ParseDecimal(JsonNode node) => decimal.TryParse(node?.ToString(), NumberStyles.Any, CultureInfo.InvariantCulture, out var value) ? value : 0;
    private static string FirstNonEmpty(params string[] values) => values.FirstOrDefault(value => !string.IsNullOrWhiteSpace(value))?.Trim() ?? string.Empty;
    private static bool IsSupportedImageType(string mimeType) => mimeType is "image/jpeg" or "image/png" or "image/gif" or "image/webp";
    private static bool LooksLikeBase64(string value) => value.Length is > 128 and < 20_000_000 && value.Length % 4 == 0 && value.All(character => char.IsLetterOrDigit(character) || character is '+' or '/' or '=');
    private static string DetectImageMimeType(byte[] bytes) =>
        bytes.Length > 3 && bytes[0] == 0xFF && bytes[1] == 0xD8 ? "image/jpeg" :
        bytes.Length > 8 && bytes[0] == 0x89 && bytes[1] == 0x50 ? "image/png" :
        bytes.Length > 6 && bytes[0] == 0x47 && bytes[1] == 0x49 ? "image/gif" :
        bytes.Length > 12 && bytes[0] == 0x52 && bytes[1] == 0x49 ? "image/webp" : null;
}

public sealed class KorgunProductImportResult
{
    public int Total { get; set; }
    public int Processed { get; set; }
    public int Created { get; set; }
    public int Updated { get; set; }
    public int Skipped { get; set; }
    public int Failed { get; set; }
    public IList<string> Errors { get; } = new List<string>();
    public void AddError(string error)
    {
        if (Errors.Count < 50)
            Errors.Add(error.Length > 600 ? error[..600] : error);
    }
}

internal sealed record KorgunPrice(decimal Amount, string Description, string Currency);
internal sealed record KorgunCatalogItem(string Name, string Code);

internal sealed class StringTupleComparer : IEqualityComparer<(string Name, string Code)>
{
    public static StringTupleComparer OrdinalIgnoreCase { get; } = new();
    public bool Equals((string Name, string Code) x, (string Name, string Code) y) =>
        string.Equals(x.Name, y.Name, StringComparison.OrdinalIgnoreCase) && string.Equals(x.Code, y.Code, StringComparison.OrdinalIgnoreCase);
    public int GetHashCode((string Name, string Code) value) => HashCode.Combine(
        StringComparer.OrdinalIgnoreCase.GetHashCode(value.Name ?? string.Empty),
        StringComparer.OrdinalIgnoreCase.GetHashCode(value.Code ?? string.Empty));
}
