using Nop.Web.Framework.Models;

namespace Nop.Plugin.Misc.Korgun.Models;

public record ProductImportStatusModel : BaseNopModel
{
    public string State { get; set; }
    public string Message { get; set; }
    public int Processed { get; set; }
    public int Total { get; set; }
    public int Created { get; set; }
    public int Updated { get; set; }
    public int Skipped { get; set; }
    public int Failed { get; set; }
    public IList<string> Errors { get; set; } = new List<string>();
}
