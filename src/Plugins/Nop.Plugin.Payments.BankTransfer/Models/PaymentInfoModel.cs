using Nop.Web.Framework.Models;

namespace Nop.Plugin.Payments.BankTransfer.Models;

public record PaymentInfoModel : BaseNopModel
{
    public string DescriptionText { get; set; }

    public string BankName { get; set; }

    public string AccountHolder { get; set; }

    public string Iban { get; set; }

    public string BranchCode { get; set; }

    public string BankNameLabel { get; set; }

    public string AccountHolderLabel { get; set; }

    public string IbanLabel { get; set; }

    public string BranchCodeLabel { get; set; }
}
