using Nop.Core.Configuration;

namespace Nop.Plugin.Misc.TrendyolImport;

public class TrendyolImportSettings : ISettings
{
    public string BaseUrl { get; set; } = TrendyolImportDefaults.DefaultBaseUrl;
    public string SellerId { get; set; } = string.Empty;
    public string ApiKey { get; set; } = string.Empty;
    public string ApiSecret { get; set; } = string.Empty;
    public string IntegratorName { get; set; } = "SelfIntegration";
    public int RequestTimeoutSeconds { get; set; } = 60;

    public bool IncludeArchived { get; set; }
    public bool UnpublishMissingProducts { get; set; } = true;
    public bool MatchExistingBySku { get; set; }
    public bool PublishNewProducts { get; set; } = true;
    public bool CreateMissingCategories { get; set; } = true;
    public string VariantAttributeNames { get; set; } = "Renk,Beden,Numara,Ebat,Boyut";

    public bool SyncName { get; set; } = true;
    public bool SyncDescriptions { get; set; } = true;
    public bool SyncPrice { get; set; } = true;
    public bool SyncStock { get; set; } = true;
    public bool SyncVatRate { get; set; } = true;
    public bool SyncVariants { get; set; } = true;
    public bool SyncCategory { get; set; } = true;
    public bool SyncManufacturer { get; set; } = true;
    public bool SyncPictures { get; set; } = true;
    public bool SyncSpecificationAttributes { get; set; } = true;
    public string ExcludedSpecificationAttributeNames { get; set; } = "Web Color";
}
