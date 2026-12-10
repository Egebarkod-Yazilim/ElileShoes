using Microsoft.AspNetCore.Mvc;
using Nop.Core.Infrastructure;
using Nop.Plugin.Widgets.DYSHOESHome;
using Nop.Plugin.Widgets.DYSHOESHome.Domain;
using Nop.Plugin.Widgets.DYSHOESHome.Models;
using Nop.Services.Configuration;
using Nop.Services.Media;
using Nop.Web.Framework.Components;
using Nop.Web.Framework.Infrastructure;

namespace Nop.Plugin.Widgets.DYSHOESHome.Components;

public class WidgetDYSHOESHomeViewComponent : NopViewComponent
{
    protected readonly INopFileProvider _fileProvider;
    protected readonly IPictureService _pictureService;
    protected readonly ISettingService _settingService;

    public WidgetDYSHOESHomeViewComponent(
        INopFileProvider fileProvider,
        IPictureService pictureService,
        ISettingService settingService)
    {
        _fileProvider = fileProvider;
        _pictureService = pictureService;
        _settingService = settingService;
    }

    public async Task<IViewComponentResult> InvokeAsync(string widgetZone, object additionalData)
    {
        var settings = await _settingService.LoadSettingAsync<DYSHOESHomeSettings>();
        var model = new PublicInfoModel { WidgetZone = widgetZone };

        if (string.Equals(widgetZone, DYSHOESHomeWidgetZones.Announcement, StringComparison.OrdinalIgnoreCase))
        {
            if (!settings.ShowAnnouncement || string.IsNullOrWhiteSpace(settings.AnnouncementText))
                return Content(string.Empty);

            model.ShowAnnouncement = true;
            model.AnnouncementText = DYSHOESHomeContentHelper.NormalizeText(settings.AnnouncementText);
            model.AnnouncementLinkUrl = DYSHOESHomeContentHelper.NormalizeText(settings.AnnouncementLinkUrl);
            model.AnnouncementBackgroundColor = string.IsNullOrWhiteSpace(settings.AnnouncementBackgroundColor) ? "#14110f" : settings.AnnouncementBackgroundColor;
            model.AnnouncementTextColor = string.IsNullOrWhiteSpace(settings.AnnouncementTextColor) ? "#f3efe8" : settings.AnnouncementTextColor;
            model.AnnouncementSpeedSeconds = settings.AnnouncementSpeedSeconds <= 0 ? 32 : Math.Clamp(settings.AnnouncementSpeedSeconds, 8, 120);
        }
        else if (string.Equals(widgetZone, DYSHOESHomeWidgetZones.DrawerTabs, StringComparison.OrdinalIgnoreCase))
        {
            var tabs = DYSHOESHomeContentHelper.DeserializeCards(settings.DrawerTabsJson)
                .Where(tab => tab.IsPublished && !string.IsNullOrWhiteSpace(tab.Title) && !string.IsNullOrWhiteSpace(tab.LinkUrl))
                .OrderBy(tab => tab.DisplayOrder)
                .Select(tab => new DrawerTabModel { Title = tab.Title, LinkUrl = tab.LinkUrl, IsSale = tab.Title.Contains("indirim", StringComparison.OrdinalIgnoreCase) })
                .ToList();

            if (tabs.Count == 0)
            {
                tabs = new()
                {
                    new() { Title = "2026 YAZ II", LinkUrl = "/yeni" },
                    new() { Title = "İNDİRİM!", LinkUrl = "/outlet", IsSale = true },
                    new() { Title = "SONBAHAR/KIŞ", LinkUrl = "/kadin" },
                    new() { Title = "ÇANTA", LinkUrl = "/canta" }
                };
            }

            return View("~/Plugins/Widgets.DYSHOESHome/Views/DrawerTabs.cshtml", tabs);
        }
        else if (string.Equals(widgetZone, PublicWidgetZones.HomepageBeforeCategories, StringComparison.OrdinalIgnoreCase))
        {
            if (!settings.ShowCollections)
                return Content(string.Empty);

            model.ShowCollections = true;
            model.CollectionsTitle = DYSHOESHomeContentHelper.NormalizeText(settings.CollectionsTitle);
            model.Collections = await MapCardsAsync(DYSHOESHomeContentHelper.DeserializeCards(settings.CollectionsJson));

            if (!model.Collections.Any())
                return Content(string.Empty);
        }
        else if (string.Equals(widgetZone, PublicWidgetZones.HomepageBeforeProducts, StringComparison.OrdinalIgnoreCase))
        {
            if (!settings.ShowPromoBanners)
                return Content(string.Empty);

            model.ShowPromoBanners = true;
            model.PromoBanners = await MapCardsAsync(DYSHOESHomeContentHelper.DeserializeCards(settings.PromoBannersJson));

            if (!model.PromoBanners.Any())
                return Content(string.Empty);
        }
        else if (string.Equals(widgetZone, PublicWidgetZones.HomepageBeforeBestSellers, StringComparison.OrdinalIgnoreCase))
        {
            if (!settings.ShowFeatures)
                return Content(string.Empty);

            model.ShowFeatures = true;
            model.FeaturesTitle = settings.FeaturesTitle;
            model.Features = await MapCardsAsync(DYSHOESHomeContentHelper.DeserializeCards(settings.FeaturesJson));

            if (!model.Features.Any())
                return Content(string.Empty);
        }
        else if (string.Equals(widgetZone, DYSHOESHomeWidgetZones.ProductsHeading, StringComparison.OrdinalIgnoreCase))
        {
            if (!settings.ShowProductsHeading)
                return Content(string.Empty);

            model.ShowProductsHeading = true;
            model.ProductsTitle = DYSHOESHomeContentHelper.NormalizeText(settings.ProductsTitle);
            model.ProductsSubtitle = DYSHOESHomeContentHelper.NormalizeText(settings.ProductsSubtitle);
        }
        else if (string.Equals(widgetZone, PublicWidgetZones.HomepageBottom, StringComparison.OrdinalIgnoreCase))
        {
            model.ShowAboutTeaser = settings.ShowAboutTeaser;
            model.AboutTitle = DYSHOESHomeContentHelper.NormalizeText(settings.AboutTitle);
            model.AboutText = DYSHOESHomeContentHelper.NormalizeText(settings.AboutText);
            model.AboutButtonText = DYSHOESHomeContentHelper.NormalizeText(settings.AboutButtonText);
            model.AboutButtonUrl = DYSHOESHomeContentHelper.NormalizeText(settings.AboutButtonUrl);
            model.AboutPictureUrl = settings.AboutPictureId > 0
                ? await _pictureService.GetPictureUrlAsync(settings.AboutPictureId) ?? string.Empty
                : string.Empty;

            if (string.IsNullOrWhiteSpace(model.AboutPictureUrl))
            {
                model.AboutPictureUrl = DYSHOESHomeContentHelper.AboutFallbackPictureUrl;
                if (!DYSHOESHomePictureHelper.WebPathExists(_fileProvider, model.AboutPictureUrl))
                    model.AboutPictureUrl = await _pictureService.GetDefaultPictureUrlAsync() ?? string.Empty;
            }

            model.ShowContactTeaser = settings.ShowContactTeaser;
            model.ContactTitle = DYSHOESHomeContentHelper.NormalizeText(settings.ContactTitle);
            model.ContactText = DYSHOESHomeContentHelper.NormalizeText(settings.ContactText);
            model.ContactButtonText = DYSHOESHomeContentHelper.NormalizeText(settings.ContactButtonText);
            model.ContactButtonUrl = DYSHOESHomeContentHelper.NormalizeText(settings.ContactButtonUrl);

            if (!model.ShowAboutTeaser && !model.ShowContactTeaser)
                return Content(string.Empty);
        }
        else
        {
            return Content(string.Empty);
        }

        return View("~/Plugins/Widgets.DYSHOESHome/Views/PublicInfo.cshtml", model);
    }

    protected async Task<IList<PublicCardModel>> MapCardsAsync(IEnumerable<ContentCard> cards)
    {
        var result = new List<PublicCardModel>();

        foreach (var item in cards.OrderBy(c => c.DisplayOrder))
        {
            var pictureUrl = await DYSHOESHomePictureHelper.ResolveCardPictureUrlAsync(item, _pictureService, _fileProvider);

            if (string.IsNullOrWhiteSpace(item.Title) &&
                string.IsNullOrWhiteSpace(item.Text) &&
                string.IsNullOrEmpty(pictureUrl))
                continue;

            result.Add(new PublicCardModel
            {
                PictureUrl = pictureUrl ?? string.Empty,
                Title = DYSHOESHomeContentHelper.NormalizeText(item.Title),
                Subtitle = DYSHOESHomeContentHelper.NormalizeText(item.Subtitle),
                Text = DYSHOESHomeContentHelper.NormalizeText(item.Text),
                LinkUrl = DYSHOESHomeContentHelper.NormalizeText(item.LinkUrl),
                ButtonText = DYSHOESHomeContentHelper.NormalizeText(item.ButtonText)
            });
        }

        return result;
    }
}

