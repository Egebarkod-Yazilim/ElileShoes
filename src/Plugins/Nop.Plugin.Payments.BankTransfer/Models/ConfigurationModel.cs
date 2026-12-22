using System.ComponentModel.DataAnnotations;
using Nop.Web.Framework.Models;

namespace Nop.Plugin.Payments.BankTransfer.Models;

public record ConfigurationModel : BaseNopModel
{
    [Required(ErrorMessage = "1. banka adı zorunludur.")]
    public string FirstBankName { get; set; } = string.Empty;

    [Required(ErrorMessage = "2. banka adı zorunludur.")]
    public string SecondBankName { get; set; } = string.Empty;

    [Required(ErrorMessage = "1. banka için IBAN alanı zorunludur.")]
    public string KuveytTurkIban { get; set; } = string.Empty;

    [Required(ErrorMessage = "1. banka için hesap sahibi alanı zorunludur.")]
    public string KuveytTurkAccountHolder { get; set; } = string.Empty;

    [Required(ErrorMessage = "2. banka için IBAN alanı zorunludur.")]
    public string DenizBankIban { get; set; } = string.Empty;

    [Required(ErrorMessage = "2. banka için hesap sahibi alanı zorunludur.")]
    public string DenizBankAccountHolder { get; set; } = string.Empty;
}
