using Nop.Services.Helpers;
using Nop.Core;
using Nop.Services.Common;
using Nop.Services.Configuration;
using Nop.Services.Plugins;

namespace Nop.Plugin.Misc.Korgun;

public class KorgunPlugin : BasePlugin, IMiscPlugin
{
    private readonly IWebHelper _webHelper;
    private readonly ISettingService _settingService;

    public KorgunPlugin(IWebHelper webHelper, ISettingService settingService)
    {
        _webHelper = webHelper;
        _settingService = settingService;
    }

    public override string GetConfigurationPageUrl() => $"{_webHelper.GetStoreLocation()}Admin/Korgun/Configure";

    public override async Task InstallAsync()
    {
        await _settingService.SaveSettingAsync(new KorgunSettings());
        await base.InstallAsync();
    }

    public override async Task UninstallAsync()
    {
        await _settingService.DeleteSettingAsync<KorgunSettings>();
        await base.UninstallAsync();
    }
}
