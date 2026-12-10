using Nop.Web.Framework.Models;

namespace Nop.Plugin.Payments.CashOnDeliveryCash.Models;

public record PaymentInfoModel : BaseNopModel
{
    public string DescriptionText { get; set; }
}
