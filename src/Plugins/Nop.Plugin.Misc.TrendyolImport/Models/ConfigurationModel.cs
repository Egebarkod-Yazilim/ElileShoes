using System.ComponentModel.DataAnnotations;
using Nop.Web.Framework.Models;

namespace Nop.Plugin.Misc.TrendyolImport.Models;

public record ConfigurationModel : BaseNopModel
{
    [Required, Url]
    public string BaseUrl { get; set; }
    [Required]
    public string SellerId { get; set; }
    [Required]
    public string ApiKey { get; set; }
    [DataType(DataType.Password)]
    public string ApiSecret { get; set; }
    public bool ApiSecretConfigured { get; set; }
    [StringLength(30), RegularExpression("^[A-Za-z0-9 ]*$", ErrorMessage = "Entegratör adı en fazla 30 harf/rakam olmalı.")]
    public string IntegratorName { get; set; }
    [Range(5, 300)]
    public int RequestTimeoutSeconds { get; set; }

    public bool IncludeArchived { get; set; }
    public bool UnpublishMissingProducts { get; set; }
    public bool MatchExistingBySku { get; set; }
    public bool PublishNewProducts { get; set; }
    public bool CreateMissingCategories { get; set; }
    public string VariantAttributeNames { get; set; }

    public bool SyncName { get; set; }
    public bool SyncDescriptions { get; set; }
    public bool SyncPrice { get; set; }
    public bool SyncStock { get; set; }
    public bool SyncVatRate { get; set; }
    public bool SyncVariants { get; set; }
    public bool SyncCategory { get; set; }
    public bool SyncManufacturer { get; set; }
    public bool SyncPictures { get; set; }
    public bool SyncSpecificationAttributes { get; set; }
    public string ExcludedSpecificationAttributeNames { get; set; }
}
