using Nop.Core.Configuration;

namespace Nop.Plugin.Misc.AdminModernSkin;

public class AdminModernSkinSettings : ISettings
{
    public bool Enabled { get; set; } = true;

    /// <summary>Selected preset key (elile, slate, ocean...). Empty/custom means manual colors.</summary>
    public string Preset { get; set; } = AdminModernSkinDefaults.DefaultPreset;

    public string AccentColor { get; set; } = AdminModernSkinDefaults.DefaultAccentColor;

    public string SidebarColor { get; set; } = AdminModernSkinDefaults.DefaultSidebarColor;

    public string SidebarTextColor { get; set; } = AdminModernSkinDefaults.DefaultSidebarTextColor;

    public string HeaderColor { get; set; } = AdminModernSkinDefaults.DefaultHeaderColor;

    public string SurfaceColor { get; set; } = AdminModernSkinDefaults.DefaultSurfaceColor;

    public string KpiInfoColor { get; set; } = AdminModernSkinDefaults.DefaultKpiInfoColor;

    public string KpiSuccessColor { get; set; } = AdminModernSkinDefaults.DefaultKpiSuccessColor;

    public string KpiWarningColor { get; set; } = AdminModernSkinDefaults.DefaultKpiWarningColor;

    public string KpiDangerColor { get; set; } = AdminModernSkinDefaults.DefaultKpiDangerColor;
}
