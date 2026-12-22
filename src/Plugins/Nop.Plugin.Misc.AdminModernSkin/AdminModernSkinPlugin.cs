using Nop.Services.Helpers;
using Nop.Core;
using Nop.Core.Domain.Cms;
using Nop.Plugin.Misc.AdminModernSkin.Components;
using Nop.Services.Cms;
using Nop.Services.Common;
using Nop.Services.Configuration;
using Nop.Services.Localization;
using Nop.Services.Plugins;
using Nop.Web.Framework.Infrastructure;

namespace Nop.Plugin.Misc.AdminModernSkin;

public class AdminModernSkinPlugin : BasePlugin, IMiscPlugin, IWidgetPlugin
{
    private readonly ILocalizationService _localizationService;
    private readonly ISettingService _settingService;
    private readonly IWebHelper _webHelper;
    private readonly WidgetSettings _widgetSettings;

    public AdminModernSkinPlugin(
        ILocalizationService localizationService,
        ISettingService settingService,
        IWebHelper webHelper,
        WidgetSettings widgetSettings)
    {
        _localizationService = localizationService;
        _settingService = settingService;
        _webHelper = webHelper;
        _widgetSettings = widgetSettings;
    }

    public bool HideInWidgetList => true;

    public override string GetConfigurationPageUrl() =>
        $"{_webHelper.GetStoreLocation()}Admin/AdminModernSkin/Configure";

    public Task<IList<string>> GetWidgetZonesAsync() =>
        Task.FromResult<IList<string>>(new List<string> { AdminWidgetZones.HeaderBefore });

    public Type GetWidgetViewComponent(string widgetZone) =>
        string.Equals(widgetZone, AdminWidgetZones.HeaderBefore, StringComparison.OrdinalIgnoreCase)
            ? typeof(AdminModernSkinViewComponent)
            : null;

    public override async Task InstallAsync()
    {
        await _settingService.SaveSettingAsync(new AdminModernSkinSettings());
        await EnsureWidgetActiveAsync();
        await _localizationService.AddOrUpdateLocaleResourceAsync(GetLocaleResources());
        await base.InstallAsync();
    }

    public override async Task UpdateAsync(string currentVersion, string targetVersion)
    {
        var settings = await _settingService.LoadSettingAsync<AdminModernSkinSettings>();
        settings.Preset ??= AdminModernSkinDefaults.DefaultPreset;
        settings.SidebarColor ??= AdminModernSkinDefaults.DefaultSidebarColor;
        settings.SidebarTextColor ??= AdminModernSkinDefaults.DefaultSidebarTextColor;
        settings.HeaderColor ??= AdminModernSkinDefaults.DefaultHeaderColor;
        settings.SurfaceColor ??= AdminModernSkinDefaults.DefaultSurfaceColor;
        settings.KpiInfoColor ??= AdminModernSkinDefaults.DefaultKpiInfoColor;
        settings.KpiSuccessColor ??= AdminModernSkinDefaults.DefaultKpiSuccessColor;
        settings.KpiWarningColor ??= AdminModernSkinDefaults.DefaultKpiWarningColor;
        settings.KpiDangerColor ??= AdminModernSkinDefaults.DefaultKpiDangerColor;
        await _settingService.SaveSettingAsync(settings);

        await EnsureWidgetActiveAsync();
        await _localizationService.AddOrUpdateLocaleResourceAsync(GetLocaleResources());
        await base.UpdateAsync(currentVersion, targetVersion);
    }

    public override async Task UninstallAsync()
    {
        if (_widgetSettings.ActiveWidgetSystemNames.Contains(AdminModernSkinDefaults.SystemName))
        {
            _widgetSettings.ActiveWidgetSystemNames.Remove(AdminModernSkinDefaults.SystemName);
            await _settingService.SaveSettingAsync(_widgetSettings);
        }

        await _settingService.DeleteSettingAsync<AdminModernSkinSettings>();
        await _localizationService.DeleteLocaleResourcesAsync("Plugins.Misc.AdminModernSkin");
        await base.UninstallAsync();
    }

    private async Task EnsureWidgetActiveAsync()
    {
        if (_widgetSettings.ActiveWidgetSystemNames.Contains(AdminModernSkinDefaults.SystemName))
            return;

        _widgetSettings.ActiveWidgetSystemNames.Add(AdminModernSkinDefaults.SystemName);
        await _settingService.SaveSettingAsync(_widgetSettings);
    }

    private static Dictionary<string, string> GetLocaleResources() => new()
    {
        ["Plugins.Misc.AdminModernSkin.Fields.Enabled"] = "Modern skin aktif",
        ["Plugins.Misc.AdminModernSkin.Fields.Enabled.Hint"] = "Admin paneline modern görünüm katmanını uygular. Kapatınca klasik AdminLTE geri gelir.",
        ["Plugins.Misc.AdminModernSkin.Fields.Preset"] = "Hazır tema",
        ["Plugins.Misc.AdminModernSkin.Fields.Preset.Hint"] = "Tek seçimle menü, panel ve dashboard renklerini birlikte uygular. Manuel değişince Özel olur.",
        ["Plugins.Misc.AdminModernSkin.Fields.AccentColor"] = "Vurgu rengi",
        ["Plugins.Misc.AdminModernSkin.Fields.AccentColor.Hint"] = "Butonlar, aktif menü ve link vurgusu.",
        ["Plugins.Misc.AdminModernSkin.Fields.SidebarColor"] = "Menü arka planı",
        ["Plugins.Misc.AdminModernSkin.Fields.SidebarColor.Hint"] = "Sol menü zemini.",
        ["Plugins.Misc.AdminModernSkin.Fields.SidebarTextColor"] = "Menü yazı rengi",
        ["Plugins.Misc.AdminModernSkin.Fields.SidebarTextColor.Hint"] = "Sol menüdeki yazı / ikon tonu.",
        ["Plugins.Misc.AdminModernSkin.Fields.HeaderColor"] = "Üst bar rengi",
        ["Plugins.Misc.AdminModernSkin.Fields.HeaderColor.Hint"] = "Üst navbar zemini.",
        ["Plugins.Misc.AdminModernSkin.Fields.SurfaceColor"] = "Sayfa zemini",
        ["Plugins.Misc.AdminModernSkin.Fields.SurfaceColor.Hint"] = "İçerik alanı arka planı.",
        ["Plugins.Misc.AdminModernSkin.Fields.KpiInfoColor"] = "Dashboard bilgi kutusu",
        ["Plugins.Misc.AdminModernSkin.Fields.KpiInfoColor.Hint"] = "bg-info / aqua kutular.",
        ["Plugins.Misc.AdminModernSkin.Fields.KpiSuccessColor"] = "Dashboard başarı kutusu",
        ["Plugins.Misc.AdminModernSkin.Fields.KpiSuccessColor.Hint"] = "bg-success / green kutular.",
        ["Plugins.Misc.AdminModernSkin.Fields.KpiWarningColor"] = "Dashboard uyarı kutusu",
        ["Plugins.Misc.AdminModernSkin.Fields.KpiWarningColor.Hint"] = "bg-warning / yellow kutular.",
        ["Plugins.Misc.AdminModernSkin.Fields.KpiDangerColor"] = "Dashboard tehlike kutusu",
        ["Plugins.Misc.AdminModernSkin.Fields.KpiDangerColor.Hint"] = "bg-danger / red kutular."
    };
}
