using Nop.Services.Helpers;
using Nop.Core;
using Nop.Core.Domain.Cms;
using Nop.Plugin.Misc.TrendyolImport.Components;
using Nop.Services.Cms;
using Nop.Services.Common;
using Nop.Services.Configuration;
using Nop.Services.Plugins;
using Nop.Web.Framework.Infrastructure;

namespace Nop.Plugin.Misc.TrendyolImport;

public class TrendyolImportPlugin : BasePlugin, IMiscPlugin, IWidgetPlugin
{
    private readonly IWebHelper _webHelper;
    private readonly ISettingService _settingService;
    private readonly WidgetSettings _widgetSettings;

    public TrendyolImportPlugin(IWebHelper webHelper, ISettingService settingService, WidgetSettings widgetSettings)
    {
        _webHelper = webHelper;
        _settingService = settingService;
        _widgetSettings = widgetSettings;
    }

    public bool HideInWidgetList => true;

    public override string GetConfigurationPageUrl() => $"{_webHelper.GetStoreLocation()}Admin/TrendyolImport/Configure";

    public Task<IList<string>> GetWidgetZonesAsync() =>
        Task.FromResult<IList<string>>(new List<string> { AdminWidgetZones.ProductListButtons });

    public Type GetWidgetViewComponent(string widgetZone) =>
        widgetZone == AdminWidgetZones.ProductListButtons ? typeof(TrendyolImportButtonViewComponent) : null;

    public override async Task InstallAsync()
    {
        await _settingService.SaveSettingAsync(new TrendyolImportSettings());
        if (!_widgetSettings.ActiveWidgetSystemNames.Contains(TrendyolImportDefaults.SystemName))
        {
            _widgetSettings.ActiveWidgetSystemNames.Add(TrendyolImportDefaults.SystemName);
            await _settingService.SaveSettingAsync(_widgetSettings);
        }
        await base.InstallAsync();
    }

    public override async Task UninstallAsync()
    {
        if (_widgetSettings.ActiveWidgetSystemNames.Contains(TrendyolImportDefaults.SystemName))
        {
            _widgetSettings.ActiveWidgetSystemNames.Remove(TrendyolImportDefaults.SystemName);
            await _settingService.SaveSettingAsync(_widgetSettings);
        }
        await _settingService.DeleteSettingAsync<TrendyolImportSettings>();
        await base.UninstallAsync();
    }
}
