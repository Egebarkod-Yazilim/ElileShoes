using Nop.Core.Configuration;

namespace Nop.Plugin.Payments.BankTransfer;

public class BankTransferPaymentSettings : ISettings
{
    public string FirstBankName { get; set; } = "Kuveyt Türk";
    public string SecondBankName { get; set; } = "DenizBank";
    public string KuveytTurkIban { get; set; } = "TR09 0020 5000 0910 8105 0000 02";
    public string KuveytTurkAccountHolder { get; set; } = "Narinbebe Ayakkabı ve Tekstil Sanayi Ticaret Ltd. Şti.";
    public string DenizBankIban { get; set; } = "TR85 0013 4000 0035 2905 1000 23";
    public string DenizBankAccountHolder { get; set; } = "Narinbebe Ayakkabı Tekstil ve Gıda Sanayi ticaret ltd şti";
}
