using Nop.Core.Configuration;

namespace Nop.Plugin.Misc.Korgun;

public class KorgunSettings : ISettings
{
    public string BaseUrl { get; set; } = "http://31.40.199.172:2010";
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public int RequestTimeoutSeconds { get; set; } = 30;
    public bool SyncName { get; set; } = true;
    public bool SyncDescriptions { get; set; } = true;
    public bool SyncPrice { get; set; } = true;
    public bool SyncVatRate { get; set; } = true;
    public bool SyncStock { get; set; } = true;
    public bool SyncVariants { get; set; } = true;
    public bool SyncCategory { get; set; } = true;
    public bool SyncManufacturer { get; set; } = true;
    public bool SyncPictures { get; set; } = true;
    public bool UseCdnPictures { get; set; } = true;
    public string CdnBaseUrl { get; set; } = "https://resim.egebarkod.com";
    public string CdnCompanyName { get; set; } = "Dyshoes";
    public string CdnImageSourceUrl { get; set; } = string.Empty;
    public bool CdnCompanyCreated { get; set; }
    public bool SyncPublicationStatus { get; set; } = true;
}
