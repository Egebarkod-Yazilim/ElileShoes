using System.ComponentModel.DataAnnotations;
using Nop.Web.Framework.Models;

namespace Nop.Plugin.Payments.BankTransfer.Models;

public record ConfigurationModel : BaseNopModel
{
    [Required(ErrorMessage = "Kuveyt Türk IBAN alanı zorunludur.")]
    public string KuveytTurkIban { get; set; } = string.Empty;

    [Required(ErrorMessage = "Kuveyt Türk hesap sahibi alanı zorunludur.")]
    public string KuveytTurkAccountHolder { get; set; } = string.Empty;

    [Required(ErrorMessage = "DenizBank IBAN alanı zorunludur.")]
    public string DenizBankIban { get; set; } = string.Empty;

    [Required(ErrorMessage = "DenizBank hesap sahibi alanı zorunludur.")]
    public string DenizBankAccountHolder { get; set; } = string.Empty;
}
