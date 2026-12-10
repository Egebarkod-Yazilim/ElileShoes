using Nop.Core.Configuration;

namespace Nop.Plugin.Payments.PayTr;

/// <summary>
/// Represents settings of the PayTR payment plugin
/// </summary>
public class PayTrPaymentSettings : ISettings
{
    /// <summary>
    /// Gets or sets the PayTR merchant id
    /// </summary>
    public string MerchantId { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the PayTR merchant key
    /// </summary>
    public string MerchantKey { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the PayTR merchant salt
    /// </summary>
    public string MerchantSalt { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets a value indicating whether test mode is enabled
    /// </summary>
    public bool TestMode { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether debug mode is enabled
    /// </summary>
    public bool DebugOn { get; set; } = true;

    /// <summary>
    /// Gets or sets a value indicating whether installments are disabled (1 = no installment)
    /// </summary>
    public int NoInstallment { get; set; }

    /// <summary>
    /// Gets or sets the maximum installment count (0 = use PayTR default)
    /// </summary>
    public int MaxInstallment { get; set; }

    /// <summary>
    /// Gets or sets the payment currency
    /// </summary>
    public string Currency { get; set; } = "TL";

    /// <summary>
    /// Gets or sets the payment form language
    /// </summary>
    public string Language { get; set; } = "tr";

    /// <summary>
    /// Gets or sets the payment timeout in minutes
    /// </summary>
    public int TimeoutLimit { get; set; } = 30;

    /// <summary>
    /// Gets or sets a value indicating whether to "additional fee" is specified as percentage. true - percentage, false - fixed value.
    /// </summary>
    public bool AdditionalFeePercentage { get; set; }

    /// <summary>
    /// Gets or sets an additional fee
    /// </summary>
    public decimal AdditionalFee { get; set; }
}
