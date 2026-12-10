using Microsoft.AspNetCore.Mvc.Rendering;
using Nop.Web.Framework.Models;
using Nop.Web.Framework.Mvc.ModelBinding;

namespace Nop.Plugin.Misc.AdminModernSkin.Models;

public record ConfigurationModel : BaseNopModel
{
    [NopResourceDisplayName("Plugins.Misc.AdminModernSkin.Fields.Enabled")]
    public bool Enabled { get; set; }

    [NopResourceDisplayName("Plugins.Misc.AdminModernSkin.Fields.Preset")]
    public string Preset { get; set; }

    public IList<SelectListItem> AvailablePresets { get; set; } = new List<SelectListItem>();

    [NopResourceDisplayName("Plugins.Misc.AdminModernSkin.Fields.AccentColor")]
    public string AccentColor { get; set; }

    [NopResourceDisplayName("Plugins.Misc.AdminModernSkin.Fields.SidebarColor")]
    public string SidebarColor { get; set; }

    [NopResourceDisplayName("Plugins.Misc.AdminModernSkin.Fields.SidebarTextColor")]
    public string SidebarTextColor { get; set; }

    [NopResourceDisplayName("Plugins.Misc.AdminModernSkin.Fields.HeaderColor")]
    public string HeaderColor { get; set; }

    [NopResourceDisplayName("Plugins.Misc.AdminModernSkin.Fields.SurfaceColor")]
    public string SurfaceColor { get; set; }

    [NopResourceDisplayName("Plugins.Misc.AdminModernSkin.Fields.KpiInfoColor")]
    public string KpiInfoColor { get; set; }

    [NopResourceDisplayName("Plugins.Misc.AdminModernSkin.Fields.KpiSuccessColor")]
    public string KpiSuccessColor { get; set; }

    [NopResourceDisplayName("Plugins.Misc.AdminModernSkin.Fields.KpiWarningColor")]
    public string KpiWarningColor { get; set; }

    [NopResourceDisplayName("Plugins.Misc.AdminModernSkin.Fields.KpiDangerColor")]
    public string KpiDangerColor { get; set; }
}
