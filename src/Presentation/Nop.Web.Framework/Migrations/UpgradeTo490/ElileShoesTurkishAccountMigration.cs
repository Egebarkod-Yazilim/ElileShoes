using FluentMigrator;
using Nop.Core.Infrastructure;
using Nop.Data;
using Nop.Data.Migrations;
using Nop.Services.Localization;
using Nop.Services.Messages;

namespace Nop.Web.Framework.Migrations.UpgradeTo490;

[NopMigration("2026-12-22 10:00:00", "Elile Shoes Turkish account translations", MigrationProcessType.Update)]
public class ElileShoesTurkishAccountMigration : Migration
{
    public override void Up()
    {
        if (!DataSettingsManager.IsDatabaseInstalled())
            return;

        var languageService = EngineContext.Current.Resolve<ILanguageService>();
        var localizationService = EngineContext.Current.Resolve<ILocalizationService>();
        var localizedEntityService = EngineContext.Current.Resolve<ILocalizedEntityService>();
        var subscriptionTypeService = EngineContext.Current.Resolve<INewsLetterSubscriptionTypeService>();
        var languages = languageService.GetAllLanguagesAsync(showHidden: true).GetAwaiter().GetResult()
            .Where(language => string.Equals(language.LanguageCulture, "tr", StringComparison.OrdinalIgnoreCase)
                || language.LanguageCulture?.StartsWith("tr-", StringComparison.OrdinalIgnoreCase) == true)
            .ToList();

        if (languages.Count == 0)
            return;

        var subscriptionTypes = subscriptionTypeService.GetAllNewsLetterSubscriptionTypesAsync()
            .GetAwaiter().GetResult();

        foreach (var language in languages)
        {
            localizationService.AddOrUpdateLocaleResourceAsync(new Dictionary<string, string>
            {
                ["Account.CustomerRecurringPayments"] = "Tekrarlayan Ödemeler",
                ["Account.CustomerRecurringPayments.NoPayments"] = "Tekrarlayan ödemeniz bulunmuyor.",
                ["Account.SubscribeToNewsletter"] = "Bülten Aboneliği"
            }, language.Id).GetAwaiter().GetResult();

            foreach (var subscriptionType in subscriptionTypes.Where(type =>
                string.Equals(type.Name?.Trim(), "Newsletter", StringComparison.OrdinalIgnoreCase)))
            {
                localizedEntityService.SaveLocalizedValueAsync(subscriptionType, type => type.Name,
                    "Haber Bülteni", language.Id).GetAwaiter().GetResult();
            }
        }
    }

    public override void Down()
    {
    }
}
