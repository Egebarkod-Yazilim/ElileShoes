using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Nop.Web.Framework.Mvc.Routing;

namespace Nop.Plugin.Payments.PayTr.Infrastructure;

/// <summary>
/// Represents plugin route provider
/// </summary>
public class RouteProvider : IRouteProvider
{
    /// <summary>
    /// Gets a priority of route provider
    /// </summary>
    public int Priority => -1;

    /// <summary>
    /// Register routes
    /// </summary>
    public void RegisterRoutes(IEndpointRouteBuilder endpointRouteBuilder)
    {
        endpointRouteBuilder.MapControllerRoute(
            name: "Plugin.Payments.PayTr.Configure",
            pattern: "Admin/PaymentPayTr/Configure",
            defaults: new { controller = "PaymentPayTr", action = "Configure" });

        endpointRouteBuilder.MapControllerRoute(
            name: "Plugin.Payments.PayTr.Pay",
            pattern: "PaymentPayTr/Pay/{orderGuid:guid}",
            defaults: new { controller = "PaymentPayTr", action = "Pay" });

        endpointRouteBuilder.MapControllerRoute(
            name: "Plugin.Payments.PayTr.Callback",
            pattern: "Plugins/PaymentPayTr/Callback",
            defaults: new { controller = "PaymentPayTr", action = "Callback" });

        // PayTR merchant panels may be configured with the iFrame plugin callback URL.
        endpointRouteBuilder.MapControllerRoute(
            name: "Plugin.Payments.PayTr.Callback.PaytrIframe",
            pattern: "Plugins/PaymentPaytrIframe/Callback",
            defaults: new { controller = "PaymentPayTr", action = "Callback" });

        // Keep the shorter URL working for PayTR panel configurations that omit "Plugins/".
        endpointRouteBuilder.MapControllerRoute(
            name: "Plugin.Payments.PayTr.Callback.Legacy",
            pattern: "PaymentPayTr/Callback",
            defaults: new { controller = "PaymentPayTr", action = "Callback" });

        endpointRouteBuilder.MapControllerRoute(
            name: "Plugin.Payments.PayTr.Success",
            pattern: "PaymentPayTr/Success",
            defaults: new { controller = "PaymentPayTr", action = "Success" });

        endpointRouteBuilder.MapControllerRoute(
            name: "Plugin.Payments.PayTr.Fail",
            pattern: "PaymentPayTr/Fail",
            defaults: new { controller = "PaymentPayTr", action = "Fail" });
    }
}
