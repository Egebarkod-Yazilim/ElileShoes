using Nop.Services.Events;
using Nop.Services.Plugins;
using Nop.Services.Security;
using Nop.Web.Framework.Events;
using Nop.Web.Framework.Menu;

namespace Nop.Plugin.Misc.TrendyolImport.Services;

public sealed class TrendyolAdminMenuEventConsumer : IConsumer<AdminMenuCreatedEvent>
{
    private const string MenuSystemName = "TrendyolImportSettings";

    private readonly IPluginManager<IPlugin> _pluginManager;

    public TrendyolAdminMenuEventConsumer(IPluginManager<IPlugin> pluginManager)
    {
        _pluginManager = pluginManager;
    }

    public async Task HandleEventAsync(AdminMenuCreatedEvent eventMessage)
    {
        var plugin = await _pluginManager.LoadPluginBySystemNameAsync(TrendyolImportDefaults.SystemName);
        if (plugin is null || !_pluginManager.IsPluginActive(plugin, [TrendyolImportDefaults.SystemName]))
            return;

        var configurationMenu = eventMessage.RootMenuItem.GetItemBySystemName("Configuration");
        if (configurationMenu is null || configurationMenu.GetItemBySystemName(MenuSystemName) is not null)
            return;

        configurationMenu.ChildNodes.Add(new AdminMenuItem
        {
            SystemName = MenuSystemName,
            Title = "Trendyol Ürün Aktarımı",
            Url = eventMessage.GetMenuItemUrl("TrendyolImport", "Configure"),
            IconClass = "fas fa-cloud-arrow-down",
            PermissionNames = [StandardPermission.Configuration.MANAGE_PLUGINS]
        });
    }
}
