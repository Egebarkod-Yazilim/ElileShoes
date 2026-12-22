using FluentMigrator;
using Nop.Core.Domain.Common;
using Nop.Core.Infrastructure;
using Nop.Data;
using Nop.Data.Migrations;
using Nop.Services.Configuration;
using Nop.Services.Stores;

namespace Nop.Web.Framework.Migrations.UpgradeTo490;

[NopMigration("2026-09-02 09:00:00", "DYSHOES store title and favicon branding", MigrationProcessType.Update)]
public class DYSHOESBrandingMigration : Migration
{
    public override void Up()
    {
        if (!DataSettingsManager.IsDatabaseInstalled())
            return;

        var storeService = EngineContext.Current.Resolve<IStoreService>();
        var settingService = EngineContext.Current.Resolve<ISettingService>();

        foreach (var store in storeService.GetAllStoresAsync().GetAwaiter().GetResult())
        {
            var isPlaceholderName = string.Equals(store.Name, "Your store name", StringComparison.OrdinalIgnoreCase)
                || string.IsNullOrWhiteSpace(store.Name);
            var isPlaceholderTitle = string.Equals(store.DefaultTitle, "Your store", StringComparison.OrdinalIgnoreCase)
                || string.IsNullOrWhiteSpace(store.DefaultTitle);
            var isPlaceholderHomeTitle = string.Equals(store.HomepageTitle, "Home page title", StringComparison.OrdinalIgnoreCase);

            if (!isPlaceholderName && !isPlaceholderTitle && !isPlaceholderHomeTitle)
                continue;

            if (isPlaceholderName)
                store.Name = "Elile Shoes";
            if (isPlaceholderTitle)
                store.DefaultTitle = "Elile Shoes";
            if (isPlaceholderHomeTitle)
                store.HomepageTitle = string.Empty;

            storeService.UpdateStoreAsync(store).GetAwaiter().GetResult();
        }

        var commonSettings = settingService.LoadSettingAsync<CommonSettings>().GetAwaiter().GetResult();
        commonSettings.FaviconAndAppIconsHeadCode =
            "<link rel=\"apple-touch-icon\" sizes=\"180x180\" href=\"/icons/icons_0/apple-touch-icon.png?v=ELILESHOES1\">" +
            "<link rel=\"icon\" type=\"image/png\" sizes=\"32x32\" href=\"/icons/icons_0/favicon-32x32.png?v=ELILESHOES1\">" +
            "<link rel=\"icon\" type=\"image/png\" sizes=\"192x192\" href=\"/icons/icons_0/android-chrome-192x192.png?v=ELILESHOES1\">" +
            "<link rel=\"icon\" type=\"image/png\" sizes=\"16x16\" href=\"/icons/icons_0/favicon-16x16.png?v=ELILESHOES1\">" +
            "<link rel=\"manifest\" href=\"/icons/icons_0/site.webmanifest?v=ELILESHOES1\">" +
            "<link rel=\"mask-icon\" href=\"/icons/icons_0/safari-pinned-tab.svg?v=ELILESHOES1\" color=\"#c4a574\">" +
            "<link rel=\"shortcut icon\" href=\"/icons/icons_0/favicon.ico?v=ELILESHOES1\">" +
            "<meta name=\"msapplication-TileColor\" content=\"#1c1814\">" +
            "<meta name=\"msapplication-TileImage\" content=\"/icons/icons_0/mstile-144x144.png?v=ELILESHOES1\">" +
            "<meta name=\"msapplication-config\" content=\"/icons/icons_0/browserconfig.xml?v=ELILESHOES1\">" +
            "<meta name=\"theme-color\" content=\"#1c1814\">";
        settingService.SaveSettingAsync(commonSettings, settings => settings.FaviconAndAppIconsHeadCode).GetAwaiter().GetResult();
    }

    public override void Down()
    {
    }
}

