namespace Nop.Plugin.Misc.TrendyolImport.Services;

#region Product V2 API (GET /integration/product/sellers/{sellerId}/products/approved)

public sealed class TrendyolContentPage
{
    public int Page { get; set; }
    public int Size { get; set; }
    public int TotalPages { get; set; }
    public long TotalElements { get; set; }
    public string NextPageToken { get; set; }
    public List<TrendyolContent> Content { get; set; } = new();
}

/// <summary>
/// A Trendyol content (one model in one color). Contents of the same model share <see cref="ProductMainId"/>.
/// </summary>
public sealed class TrendyolContent
{
    public long? ContentId { get; set; }
    public string ProductMainId { get; set; }
    public TrendyolNamedEntity Brand { get; set; }
    public TrendyolNamedEntity Category { get; set; }
    public string Title { get; set; }
    public string Description { get; set; }
    public List<TrendyolImage> Images { get; set; } = new();
    public List<TrendyolAttribute> Attributes { get; set; } = new();
    public List<TrendyolVariant> Variants { get; set; } = new();
    public string CurrencyType { get; set; }
}

public sealed class TrendyolVariant
{
    public long? VariantId { get; set; }
    public string Barcode { get; set; }
    public string StockCode { get; set; }
    public List<TrendyolAttribute> Attributes { get; set; } = new();
    public string ProductUrl { get; set; }
    public bool OnSale { get; set; }
    public bool Archived { get; set; }
    public bool Blacklisted { get; set; }
    public bool Locked { get; set; }
    public TrendyolStock Stock { get; set; }
    public TrendyolPrice Price { get; set; }
    public string CurrencyType { get; set; }
    public decimal? VatRate { get; set; }
}

public sealed class TrendyolNamedEntity
{
    public long? Id { get; set; }
    public string Name { get; set; }
}

public sealed class TrendyolStock
{
    public int? Quantity { get; set; }
}

public sealed class TrendyolPrice
{
    public decimal? SalePrice { get; set; }
    public decimal? ListPrice { get; set; }
    public string CurrencyType { get; set; }
    public string Currency { get; set; }
}

public sealed class TrendyolImage
{
    public string Url { get; set; }
}

public sealed class TrendyolAttribute
{
    public long? AttributeId { get; set; }
    public string AttributeName { get; set; }
    public string AttributeValue { get; set; }
}

#endregion

/// <summary>
/// One sellable barcode flattened with its content data; the importer groups these by <see cref="ProductMainId"/>.
/// </summary>
public sealed class TrendyolProduct
{
    public string Barcode { get; set; }
    public string StockCode { get; set; }
    public string ProductMainId { get; set; }
    public string Title { get; set; }
    public string Description { get; set; }
    public string Brand { get; set; }
    public string CategoryName { get; set; }
    public decimal ListPrice { get; set; }
    public decimal SalePrice { get; set; }
    /// <summary>ISO currency of the amounts above before they are normalized to TRY. Empty means TRY.</summary>
    public string Currency { get; set; }
    public int Quantity { get; set; }
    public decimal? VatRate { get; set; }
    public bool Archived { get; set; }
    public bool OnSale { get; set; }
    public List<string> ImageUrls { get; set; } = new();
    public List<TrendyolAttribute> Attributes { get; set; } = new();
}
