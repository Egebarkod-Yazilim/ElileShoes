using Nop.Services.Events;
using Nop.Services.Plugins;
using Nop.Services.Security;
using Nop.Web.Framework.Events;
using Nop.Web.Framework.Menu;

namespace Nop.Plugin.Misc.Korgun.Services;

public sealed class KorgunAdminMenuEventConsumer : IConsumer<AdminMenuCreatedEvent>
{
    private readonly IPluginManager<IPlugin> _pluginManager;

    public KorgunAdminMenuEventConsumer(IPluginManager<IPlugin> pluginManager)
    {
        _pluginManager = pluginManager;
    }

    public async Task HandleEventAsync(AdminMenuCreatedEvent eventMessage)
    {
        var plugin = await _pluginManager.LoadPluginBySystemNameAsync(KorgunDefaults.SystemName);
        if (plugin is null || !_pluginManager.IsPluginActive(plugin, [KorgunDefaults.SystemName]))
            return;

        var configurationMenu = eventMessage.RootMenuItem.GetItemBySystemName("Configuration");
        if (configurationMenu is null || configurationMenu.GetItemBySystemName("KorgunApiSettings") is not null)
            return;

        configurationMenu.ChildNodes.Add(new AdminMenuItem
        {
            SystemName = "KorgunApiSettings",
            Title = "Korgün API Ayarları",
            Url = eventMessage.GetMenuItemUrl("Korgun", "Configure"),
            IconClass = "fas fa-plug",
            PermissionNames = [StandardPermission.Configuration.MANAGE_PLUGINS]
        });
    }
}
