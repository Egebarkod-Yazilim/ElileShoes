using Nop.Web.Framework.Models;
using Nop.Web.Framework.Mvc.ModelBinding;

namespace Nop.Plugin.Payments.PayTr.Models;

public record ConfigurationModel : BaseNopModel
{
    public int ActiveStoreScopeConfiguration { get; set; }

    [NopResourceDisplayName("Plugins.Payments.PayTr.Fields.MerchantId")]
    public string MerchantId { get; set; } = string.Empty;
    public bool MerchantId_OverrideForStore { get; set; }

    [NopResourceDisplayName("Plugins.Payments.PayTr.Fields.MerchantKey")]
    public string MerchantKey { get; set; } = string.Empty;
    public bool MerchantKey_OverrideForStore { get; set; }

    [NopResourceDisplayName("Plugins.Payments.PayTr.Fields.MerchantSalt")]
    public string MerchantSalt { get; set; } = string.Empty;
    public bool MerchantSalt_OverrideForStore { get; set; }

    [NopResourceDisplayName("Plugins.Payments.PayTr.Fields.TestMode")]
    public bool TestMode { get; set; }
    public bool TestMode_OverrideForStore { get; set; }

    [NopResourceDisplayName("Plugins.Payments.PayTr.Fields.DebugOn")]
    public bool DebugOn { get; set; }
    public bool DebugOn_OverrideForStore { get; set; }

    [NopResourceDisplayName("Plugins.Payments.PayTr.Fields.NoInstallment")]
    public int NoInstallment { get; set; }
    public bool NoInstallment_OverrideForStore { get; set; }

    [NopResourceDisplayName("Plugins.Payments.PayTr.Fields.MaxInstallment")]
    public int MaxInstallment { get; set; }
    public bool MaxInstallment_OverrideForStore { get; set; }

    [NopResourceDisplayName("Plugins.Payments.PayTr.Fields.Currency")]
    public string Currency { get; set; } = "TL";
    public bool Currency_OverrideForStore { get; set; }

    [NopResourceDisplayName("Plugins.Payments.PayTr.Fields.Language")]
    public string Language { get; set; } = "tr";
    public bool Language_OverrideForStore { get; set; }

    [NopResourceDisplayName("Plugins.Payments.PayTr.Fields.TimeoutLimit")]
    public int TimeoutLimit { get; set; } = 30;
    public bool TimeoutLimit_OverrideForStore { get; set; }

    [NopResourceDisplayName("Plugins.Payments.PayTr.Fields.AdditionalFee")]
    public decimal AdditionalFee { get; set; }
    public bool AdditionalFee_OverrideForStore { get; set; }

    [NopResourceDisplayName("Plugins.Payments.PayTr.Fields.AdditionalFeePercentage")]
    public bool AdditionalFeePercentage { get; set; }
    public bool AdditionalFeePercentage_OverrideForStore { get; set; }
}
