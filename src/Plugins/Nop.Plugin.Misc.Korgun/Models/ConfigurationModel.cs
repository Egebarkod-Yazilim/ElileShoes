using System.ComponentModel.DataAnnotations;
using Nop.Web.Framework.Models;

namespace Nop.Plugin.Misc.Korgun.Models;

public record ConfigurationModel : BaseNopModel
{
    [Required, Url]
    public string BaseUrl { get; set; }
    [Required, EmailAddress]
    public string Email { get; set; }
    [DataType(DataType.Password)]
    public string Password { get; set; }
    public bool PasswordConfigured { get; set; }
    [Range(1, 300)]
    public int RequestTimeoutSeconds { get; set; }
    public bool SyncName { get; set; }
    public bool SyncDescriptions { get; set; }
    public bool SyncPrice { get; set; }
    public bool SyncVatRate { get; set; }
    public bool SyncStock { get; set; }
    public bool SyncVariants { get; set; }
    public bool SyncCategory { get; set; }
    public bool SyncManufacturer { get; set; }
    public bool SyncPictures { get; set; }
    public bool UseCdnPictures { get; set; }
    [Required, Url]
    public string CdnBaseUrl { get; set; }
    [Required]
    public string CdnCompanyName { get; set; }
    [Url]
    public string CdnImageSourceUrl { get; set; }
    public bool SyncPublicationStatus { get; set; }
    public int EndpointCount { get; set; }
}
