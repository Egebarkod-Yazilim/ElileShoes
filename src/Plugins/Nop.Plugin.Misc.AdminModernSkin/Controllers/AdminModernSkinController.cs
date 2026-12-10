using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Nop.Plugin.Misc.AdminModernSkin.Models;
using Nop.Services.Configuration;
using Nop.Services.Localization;
using Nop.Services.Messages;
using Nop.Services.Security;
using Nop.Web.Framework;
using Nop.Web.Framework.Controllers;
using Nop.Web.Framework.Mvc.Filters;

namespace Nop.Plugin.Misc.AdminModernSkin.Controllers;

[AuthorizeAdmin]
[Area(AreaNames.ADMIN)]
[AutoValidateAntiforgeryToken]
public class AdminModernSkinController : BasePluginController
{
    private const string ConfigureView = "~/Plugins/Misc.AdminModernSkin/Views/Configure.cshtml";

    private readonly ILocalizationService _localizationService;
    private readonly INotificationService _notificationService;
    private readonly ISettingService _settingService;

    public AdminModernSkinController(
        ILocalizationService localizationService,
        INotificationService notificationService,
        ISettingService settingService)
    {
        _localizationService = localizationService;
        _notificationService = notificationService;
        _settingService = settingService;
    }

    [CheckPermission(StandardPermission.Configuration.MANAGE_PLUGINS)]
    public async Task<IActionResult> Configure()
    {
        var settings = await _settingService.LoadSettingAsync<AdminModernSkinSettings>();
        return View(ConfigureView, PrepareModel(settings));
    }

    [HttpPost]
    [CheckPermission(StandardPermission.Configuration.MANAGE_PLUGINS)]
    public async Task<IActionResult> Configure(ConfigurationModel model)
    {
        var settings = await _settingService.LoadSettingAsync<AdminModernSkinSettings>();

        // Applying a named preset overwrites individual colors so users don't retune every field.
        if (!string.IsNullOrWhiteSpace(model.Preset)
            && !string.Equals(model.Preset, "custom", StringComparison.OrdinalIgnoreCase)
            && AdminModernSkinDefaults.Presets.TryGetValue(model.Preset, out var preset))
        {
            settings.Preset = model.Preset;
            settings.AccentColor = preset.AccentColor;
            settings.SidebarColor = preset.SidebarColor;
            settings.SidebarTextColor = preset.SidebarTextColor;
            settings.HeaderColor = preset.HeaderColor;
            settings.SurfaceColor = preset.SurfaceColor;
            settings.KpiInfoColor = preset.KpiInfoColor;
            settings.KpiSuccessColor = preset.KpiSuccessColor;
            settings.KpiWarningColor = preset.KpiWarningColor;
            settings.KpiDangerColor = preset.KpiDangerColor;
        }
        else
        {
            settings.Preset = "custom";
            settings.AccentColor = AdminModernSkinColorHelper.Normalize(model.AccentColor, AdminModernSkinDefaults.DefaultAccentColor);
            settings.SidebarColor = AdminModernSkinColorHelper.Normalize(model.SidebarColor, AdminModernSkinDefaults.DefaultSidebarColor);
            settings.SidebarTextColor = AdminModernSkinColorHelper.Normalize(model.SidebarTextColor, AdminModernSkinDefaults.DefaultSidebarTextColor);
            settings.HeaderColor = AdminModernSkinColorHelper.Normalize(model.HeaderColor, AdminModernSkinDefaults.DefaultHeaderColor);
            settings.SurfaceColor = AdminModernSkinColorHelper.Normalize(model.SurfaceColor, AdminModernSkinDefaults.DefaultSurfaceColor);
            settings.KpiInfoColor = AdminModernSkinColorHelper.Normalize(model.KpiInfoColor, AdminModernSkinDefaults.DefaultKpiInfoColor);
            settings.KpiSuccessColor = AdminModernSkinColorHelper.Normalize(model.KpiSuccessColor, AdminModernSkinDefaults.DefaultKpiSuccessColor);
            settings.KpiWarningColor = AdminModernSkinColorHelper.Normalize(model.KpiWarningColor, AdminModernSkinDefaults.DefaultKpiWarningColor);
            settings.KpiDangerColor = AdminModernSkinColorHelper.Normalize(model.KpiDangerColor, AdminModernSkinDefaults.DefaultKpiDangerColor);
        }

        settings.Enabled = model.Enabled;
        await _settingService.SaveSettingAsync(settings);

        _notificationService.SuccessNotification(await _localizationService.GetResourceAsync("Admin.Plugins.Saved"));
        return await Configure();
    }

    private static ConfigurationModel PrepareModel(AdminModernSkinSettings settings)
    {
        var model = new ConfigurationModel
        {
            Enabled = settings.Enabled,
            Preset = string.IsNullOrWhiteSpace(settings.Preset) ? "custom" : settings.Preset,
            AccentColor = AdminModernSkinColorHelper.Normalize(settings.AccentColor, AdminModernSkinDefaults.DefaultAccentColor),
            SidebarColor = AdminModernSkinColorHelper.Normalize(settings.SidebarColor, AdminModernSkinDefaults.DefaultSidebarColor),
            SidebarTextColor = AdminModernSkinColorHelper.Normalize(settings.SidebarTextColor, AdminModernSkinDefaults.DefaultSidebarTextColor),
            HeaderColor = AdminModernSkinColorHelper.Normalize(settings.HeaderColor, AdminModernSkinDefaults.DefaultHeaderColor),
            SurfaceColor = AdminModernSkinColorHelper.Normalize(settings.SurfaceColor, AdminModernSkinDefaults.DefaultSurfaceColor),
            KpiInfoColor = AdminModernSkinColorHelper.Normalize(settings.KpiInfoColor, AdminModernSkinDefaults.DefaultKpiInfoColor),
            KpiSuccessColor = AdminModernSkinColorHelper.Normalize(settings.KpiSuccessColor, AdminModernSkinDefaults.DefaultKpiSuccessColor),
            KpiWarningColor = AdminModernSkinColorHelper.Normalize(settings.KpiWarningColor, AdminModernSkinDefaults.DefaultKpiWarningColor),
            KpiDangerColor = AdminModernSkinColorHelper.Normalize(settings.KpiDangerColor, AdminModernSkinDefaults.DefaultKpiDangerColor)
        };

        model.AvailablePresets =
        [
            new SelectListItem("Özel (manuel renkler)", "custom", model.Preset == "custom")
        ];

        foreach (var preset in AdminModernSkinDefaults.Presets)
        {
            model.AvailablePresets.Add(new SelectListItem(preset.Value.Name, preset.Key,
                string.Equals(model.Preset, preset.Key, StringComparison.OrdinalIgnoreCase)));
        }

        return model;
    }
}
