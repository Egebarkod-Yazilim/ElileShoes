using Microsoft.AspNetCore.Mvc.Rendering;
using Nop.Plugin.Misc.Korgun.Services;
using Nop.Web.Framework.Models;

namespace Nop.Plugin.Misc.Korgun.Models;

public record DataExplorerModel : BaseNopModel
{
    public string Operation { get; set; }
    public string QueryParameters { get; set; }
    public string RequestBodyJson { get; set; }
    public string ResponseJson { get; set; }
    public string Error { get; set; }
    public string Method { get; set; }
    public string ParameterHelp { get; set; }
    public string BodySchema { get; set; }
    public string BodyTemplateJson { get; set; }
    public bool HasBody { get; set; }
    public bool ConfirmMutation { get; set; }
    public bool RequiresConfirmation { get; set; }
    public IList<KorgunEndpoint> AvailableEndpoints { get; set; } = new List<KorgunEndpoint>();
}
