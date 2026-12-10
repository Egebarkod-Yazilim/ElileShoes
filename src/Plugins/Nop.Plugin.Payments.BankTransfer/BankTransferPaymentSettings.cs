using Nop.Core.Configuration;

namespace Nop.Plugin.Payments.BankTransfer;

/// <summary>
/// Represents settings of "Bank transfer" payment plugin
/// </summary>
public class BankTransferPaymentSettings : ISettings
{
    /// <summary>
    /// Gets or sets a description text
    /// </summary>
    public string DescriptionText { get; set; }

    /// <summary>
    /// Gets or sets the bank name
    /// </summary>
    public string BankName { get; set; }

    /// <summary>
    /// Gets or sets the account holder name
    /// </summary>
    public string AccountHolder { get; set; }

    /// <summary>
    /// Gets or sets the IBAN
    /// </summary>
    public string Iban { get; set; }

    /// <summary>
    /// Gets or sets the branch code
    /// </summary>
    public string BranchCode { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether to "additional fee" is specified as percentage. true - percentage, false - fixed value.
    /// </summary>
    public bool AdditionalFeePercentage { get; set; }

    /// <summary>
    /// Gets or sets an additional fee
    /// </summary>
    public decimal AdditionalFee { get; set; }
}
