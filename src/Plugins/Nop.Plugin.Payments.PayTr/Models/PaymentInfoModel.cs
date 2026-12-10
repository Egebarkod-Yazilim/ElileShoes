using Nop.Web.Framework.Models;

namespace Nop.Plugin.Payments.PayTr.Models;

public record PaymentInfoModel : BaseNopModel
{
    public string Token { get; set; } = string.Empty;

    public string ErrorMessage { get; set; } = string.Empty;

    public bool HasError => !string.IsNullOrEmpty(ErrorMessage);
}
