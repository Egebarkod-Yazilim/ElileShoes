using Microsoft.AspNetCore.Mvc;
using Nop.Plugin.Misc.AdminModernSkin.Models;
using Nop.Services.Configuration;
using Nop.Web.Framework.Components;

namespace Nop.Plugin.Misc.AdminModernSkin.Components;

public class AdminModernSkinViewComponent : NopViewComponent
{
    private readonly ISettingService _settingService;

    public AdminModernSkinViewComponent(ISettingService settingService)
    {
        _settingService = settingService;
    }

    public async Task<IViewComponentResult> InvokeAsync(string widgetZone, object additionalData = null)
    {
        var settings = await _settingService.LoadSettingAsync<AdminModernSkinSettings>();
        if (!settings.Enabled)
            return Content(string.Empty);

        // Named preset always wins so dashboard + chrome stay in sync after one choice.
        if (!string.IsNullOrWhiteSpace(settings.Preset)
            && !string.Equals(settings.Preset, "custom", StringComparison.OrdinalIgnoreCase)
            && AdminModernSkinDefaults.Presets.TryGetValue(settings.Preset, out var preset))
        {
            return View("~/Plugins/Misc.AdminModernSkin/Views/Shared/Components/AdminModernSkin/Default.cshtml",
                new SkinCssModel
                {
                    AccentColor = preset.AccentColor,
                    SidebarColor = preset.SidebarColor,
                    SidebarTextColor = preset.SidebarTextColor,
                    HeaderColor = preset.HeaderColor,
                    SurfaceColor = preset.SurfaceColor,
                    KpiInfoColor = preset.KpiInfoColor,
                    KpiSuccessColor = preset.KpiSuccessColor,
                    KpiWarningColor = preset.KpiWarningColor,
                    KpiDangerColor = preset.KpiDangerColor
                });
        }

        return View("~/Plugins/Misc.AdminModernSkin/Views/Shared/Components/AdminModernSkin/Default.cshtml",
            new SkinCssModel
            {
                AccentColor = AdminModernSkinColorHelper.Normalize(settings.AccentColor, AdminModernSkinDefaults.DefaultAccentColor),
                SidebarColor = AdminModernSkinColorHelper.Normalize(settings.SidebarColor, AdminModernSkinDefaults.DefaultSidebarColor),
                SidebarTextColor = AdminModernSkinColorHelper.Normalize(settings.SidebarTextColor, AdminModernSkinDefaults.DefaultSidebarTextColor),
                HeaderColor = AdminModernSkinColorHelper.Normalize(settings.HeaderColor, AdminModernSkinDefaults.DefaultHeaderColor),
                SurfaceColor = AdminModernSkinColorHelper.Normalize(settings.SurfaceColor, AdminModernSkinDefaults.DefaultSurfaceColor),
                KpiInfoColor = AdminModernSkinColorHelper.Normalize(settings.KpiInfoColor, AdminModernSkinDefaults.DefaultKpiInfoColor),
                KpiSuccessColor = AdminModernSkinColorHelper.Normalize(settings.KpiSuccessColor, AdminModernSkinDefaults.DefaultKpiSuccessColor),
                KpiWarningColor = AdminModernSkinColorHelper.Normalize(settings.KpiWarningColor, AdminModernSkinDefaults.DefaultKpiWarningColor),
                KpiDangerColor = AdminModernSkinColorHelper.Normalize(settings.KpiDangerColor, AdminModernSkinDefaults.DefaultKpiDangerColor)
            });
    }
}
