namespace Nop.Plugin.Misc.AdminModernSkin;

public static class AdminModernSkinDefaults
{
    public const string SystemName = "Misc.AdminModernSkin";

    public const string DefaultAccentColor = "#9a6b3c";
    public const string DefaultSidebarColor = "#151210";
    public const string DefaultSidebarTextColor = "#cfc8c0";
    public const string DefaultHeaderColor = "#ffffff";
    public const string DefaultSurfaceColor = "#f4f1ec";
    public const string DefaultKpiInfoColor = "#9a6b3c";
    public const string DefaultKpiSuccessColor = "#067647";
    public const string DefaultKpiWarningColor = "#f79009";
    public const string DefaultKpiDangerColor = "#f04438";
    public const string DefaultPreset = "elile";

    public static readonly IReadOnlyDictionary<string, SkinPreset> Presets =
        new Dictionary<string, SkinPreset>(StringComparer.OrdinalIgnoreCase)
        {
            ["elile"] = new(
                "Elile deri",
                DefaultAccentColor,
                DefaultSidebarColor,
                DefaultSidebarTextColor,
                DefaultHeaderColor,
                DefaultSurfaceColor,
                DefaultKpiInfoColor,
                DefaultKpiSuccessColor,
                DefaultKpiWarningColor,
                DefaultKpiDangerColor),
            ["slate"] = new(
                "Slate modern",
                "#4b5563",
                "#111827",
                "#d1d5db",
                "#ffffff",
                "#f3f4f6",
                "#4b5563",
                "#059669",
                "#d97706",
                "#dc2626"),
            ["ocean"] = new(
                "Ocean",
                "#0f766e",
                "#0b1f24",
                "#c8dde0",
                "#ffffff",
                "#eef5f4",
                "#0f766e",
                "#047857",
                "#ca8a04",
                "#e11d48"),
            ["ink"] = new(
                "Ink",
                "#1f2937",
                "#0b0f14",
                "#c7d0da",
                "#ffffff",
                "#eef1f4",
                "#334155",
                "#0f766e",
                "#b45309",
                "#be123c"),
            ["wine"] = new(
                "Wine",
                "#7f1d1d",
                "#1a1012",
                "#e4d0d2",
                "#ffffff",
                "#f6f0f0",
                "#9f1239",
                "#047857",
                "#c2410c",
                "#e11d48")
        };

    public sealed record SkinPreset(
        string Name,
        string AccentColor,
        string SidebarColor,
        string SidebarTextColor,
        string HeaderColor,
        string SurfaceColor,
        string KpiInfoColor,
        string KpiSuccessColor,
        string KpiWarningColor,
        string KpiDangerColor);
}
