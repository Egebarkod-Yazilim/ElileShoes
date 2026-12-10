namespace Nop.Plugin.Misc.TrendyolImport;

public static class TrendyolImportDefaults
{
    public const string SystemName = "Misc.TrendyolImport";
    public const string DefaultBaseUrl = "https://apigw.trendyol.com";
    public const string ProductsPathFormat = "integration/product/sellers/{0}/products/approved";
    public const string ImageCdnBaseUrl = "https://cdn.dsmcdn.com";
    public const int PageSize = 100;
    public const int MaxPagedItems = 10_000;

    public const string ProductMainIdAttribute = "Trendyol.ProductMainId";
    public const string PicturesAttribute = "Trendyol.Pictures";
    public const string CategoryIdAttribute = "Trendyol.CategoryId";
    public const string ManufacturerIdAttribute = "Trendyol.ManufacturerId";
    public const string AutoUnpublishedAttribute = "Trendyol.AutoUnpublished";
    public const string SpecificationOptionIdsAttribute = "Trendyol.SpecificationOptionIds";

    public const string FallbackVariantAttributeName = "Seçenek";
}
