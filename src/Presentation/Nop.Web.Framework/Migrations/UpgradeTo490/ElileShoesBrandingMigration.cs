using FluentMigrator;
using Nop.Core.Infrastructure;
using Nop.Data;
using Nop.Data.Migrations;
using Nop.Services.Stores;

namespace Nop.Web.Framework.Migrations.UpgradeTo490;

[NopMigration("2026-11-20 09:00:00", "Elile Shoes store branding", MigrationProcessType.Update)]
public class ElileShoesBrandingMigration : Migration
{
    public override void Up()
    {
        if (!DataSettingsManager.IsDatabaseInstalled())
            return;

        var storeService = EngineContext.Current.Resolve<IStoreService>();
        foreach (var store in storeService.GetAllStoresAsync().GetAwaiter().GetResult())
        {
            if (string.Equals(store.Name, "DYSHOES", StringComparison.OrdinalIgnoreCase))
                store.Name = "Elile Shoes";
            if (string.Equals(store.DefaultTitle, "DYSHOES", StringComparison.OrdinalIgnoreCase))
                store.DefaultTitle = "Elile Shoes";
            storeService.UpdateStoreAsync(store).GetAwaiter().GetResult();
        }
    }

    public override void Down()
    {
    }
}