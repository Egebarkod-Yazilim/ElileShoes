namespace Nop.Plugin.Payments.PayTr.Models;

public class PayTrCreateTokenResult
{
    public bool Success { get; set; }

    public string Token { get; set; } = string.Empty;

    public string ErrorMessage { get; set; } = string.Empty;
}
