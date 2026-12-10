using Microsoft.AspNetCore.Mvc;
using Nop.Core;
using Nop.Core.Infrastructure;
using Nop.Plugin.Widgets.DYSHOESHome.Domain;
using Nop.Plugin.Widgets.DYSHOESHome.Models;
using Nop.Plugin.Widgets.DYSHOESHome.Services;
using Nop.Services.Configuration;
using Nop.Services.Media;
using Nop.Web.Framework.Components;

namespace Nop.Plugin.Widgets.DYSHOESHome.Components;

public class DYSHOESHomepageViewComponent : NopViewComponent
{
    protected readonly IDYSHOESHomeProductService _productService;
    protected readonly INopFileProvider _fileProvider;
    protected readonly IDownloadService _downloadService;
    protected readonly IPictureService _pictureService;
    protected readonly ISettingService _settingService;
    protected readonly IStoreContext _storeContext;
    protected readonly Nop.Services.Catalog.IProductService _catalogProductService;

    public DYSHOESHomepageViewComponent(
        IDYSHOESHomeProductService productService,
        INopFileProvider fileProvider,
        IDownloadService downloadService,
        IPictureService pictureService,
        ISettingService settingService,
        IStoreContext storeContext,
        Nop.Services.Catalog.IProductService catalogProductService)
    {
        _productService = productService;
        _fileProvider = fileProvider;
        _downloadService = downloadService;
        _pictureService = pictureService;
        _settingService = settingService;
        _storeContext = storeContext;
        _catalogProductService = catalogProductService;
    }

    public async Task<IViewComponentResult> InvokeAsync()
    {
        var settings = await _settingService.LoadSettingAsync<DYSHOESHomeSettings>();

        if (!settings.UseDYSHOESHomepageLayout)
            return View("~/Plugins/Widgets.DYSHOESHome/Views/LegacyHomepage.cshtml");

        var store = await _storeContext.GetCurrentStoreAsync();
        var model = new HomepageViewModel
        {
            UseDYSHOESLayout = true,
            ShowHeroBanners = settings.ShowHeroBanners,
            HeroSliderAutoplay = settings.HeroSliderAutoplay,
            HeroSliderDelayMs = settings.HeroSliderDelayMs <= 0 ? 5000 : settings.HeroSliderDelayMs,
            HeroSliderLoop = settings.HeroSliderLoop,
            HeroSliderPagination = settings.HeroSliderPagination,
            ShowCategoryTiles = settings.ShowCategoryTiles,
            ShowNewsletter = settings.ShowNewsletter,
            NewsletterTitle = DYSHOESHomeContentHelper.NormalizeText(settings.NewsletterTitle ?? string.Empty),
            NewsletterText = DYSHOESHomeContentHelper.NormalizeText(settings.NewsletterText ?? string.Empty),
            StoreName = store.Name ?? "Elile Shoes"
        };

        if (settings.ShowHeroBanners)
            model.HeroBanners = await MapCardsAsync(DYSHOESHomeContentHelper.DeserializeCards(settings.HeroBannersJson));

        if (settings.ShowCategoryTiles)
            model.ShoeSizes = (settings.ShoeSizesCsv ?? string.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();

        model.WideBanners = await MapWideBannersAsync(DYSHOESHomeContentHelper.DeserializeCards(settings.WideBannersJson));
        model.ShowCategoryBanners = settings.ShowCategoryBanners;
        model.CategoryBannersInsertAfterIndex = settings.CategoryBannersInsertAfterIndex;
        if (settings.ShowCategoryBanners)
            model.CategoryBanners = await MapCardsAsync(DYSHOESHomeContentHelper.DeserializeCards(settings.CategoryBannersJson));

        var sections = DYSHOESHomeContentHelper.EnsureLoaferSection(
                DYSHOESHomeContentHelper.DeserializeProductSections(settings.ProductSectionsJson))
            .Where(s => s.Show)
            .OrderBy(s => s.DisplayOrder)
            .ToList();

        var sectionIndex = 0;
        foreach (var section in sections)
        {
            var carousel = await _productService.BuildCarouselAsync(section, sectionIndex);
            if (carousel is null || !carousel.Products.Any())
                continue;

            model.ProductSections.Add(new HomepageProductSectionModel
            {
                SectionIndex = sectionIndex,
                PlaceBeforeNewsletter = section.PlaceBeforeNewsletter,
                Carousel = carousel
            });
            sectionIndex++;
        }

        return View("~/Plugins/Widgets.DYSHOESHome/Views/Homepage.cshtml", model);
    }

    protected async Task<IList<PublicCardModel>> MapCardsAsync(IEnumerable<ContentCard> cards)
    {
        var result = new List<PublicCardModel>();

        foreach (var item in cards.OrderBy(c => c.DisplayOrder))
        {
            if (!item.IsPublished)
                continue;

            var videoUrl = await ResolveVideoUrlAsync(item.VideoDownloadId);
            var mobilePicture = item.MobilePictureId > 0
                ? await _pictureService.GetPictureByIdAsync(item.MobilePictureId)
                : null;
            var mobilePictureUrl = mobilePicture != null
                ? (await _pictureService.GetPictureUrlAsync(mobilePicture)).Url
                : string.Empty;
            var hasExplicitPoster = item.PictureId > 0 || !string.IsNullOrWhiteSpace(item.ImagePath);
            var pictureUrl = !string.IsNullOrWhiteSpace(videoUrl) && !hasExplicitPoster
                ? string.Empty
                : await DYSHOESHomePictureHelper.ResolveCardPictureUrlAsync(item, _pictureService, _fileProvider);

            if (string.IsNullOrWhiteSpace(item.Title) &&
                string.IsNullOrWhiteSpace(item.Text) &&
                string.IsNullOrEmpty(pictureUrl) &&
                string.IsNullOrEmpty(mobilePictureUrl) &&
                string.IsNullOrEmpty(videoUrl))
                continue;

            result.Add(new PublicCardModel
            {
                PictureUrl = pictureUrl ?? string.Empty,
                MobilePictureUrl = mobilePictureUrl,
                VideoUrl = videoUrl ?? string.Empty,
                Title = DYSHOESHomeContentHelper.NormalizeText(item.Title),
                Subtitle = DYSHOESHomeContentHelper.NormalizeText(item.Subtitle),
                Text = DYSHOESHomeContentHelper.NormalizeText(item.Text),
                LinkUrl = DYSHOESHomeContentHelper.NormalizeText(item.LinkUrl),
                ButtonText = DYSHOESHomeContentHelper.NormalizeText(item.ButtonText)
            });
        }

        return result;
    }

    protected async Task<string> ResolveVideoUrlAsync(int videoDownloadId)
    {
        if (videoDownloadId <= 0)
            return string.Empty;

        var download = await _downloadService.GetDownloadByIdAsync(videoDownloadId);
        if (download == null)
            return string.Empty;

        if (download.UseDownloadUrl)
            return download.DownloadUrl ?? string.Empty;

        return Url.Action("GetFileUpload", "Download", new { downloadId = download.DownloadGuid }) ?? string.Empty;
    }

    protected async Task<IList<WideBannerModel>> MapWideBannersAsync(IEnumerable<ContentCard> cards)
    {
        var result = new List<WideBannerModel>();

        foreach (var item in cards.OrderBy(c => c.DisplayOrder))
        {
            var pictureUrl = await DYSHOESHomePictureHelper.ResolveCardPictureUrlAsync(item, _pictureService, _fileProvider);

            if (string.IsNullOrWhiteSpace(item.Title) &&
                string.IsNullOrWhiteSpace(item.Text) &&
                string.IsNullOrEmpty(pictureUrl) &&
                string.IsNullOrWhiteSpace(item.LinkUrl))
                continue;

            result.Add(new WideBannerModel
            {
                PictureUrl = pictureUrl ?? string.Empty,
                Title = item.Title,
                Subtitle = item.Subtitle,
                Text = item.Text,
                LinkUrl = item.LinkUrl,
                ButtonText = item.ButtonText,
                InsertAfterIndex = item.InsertAfterIndex
            });
        }

        return result;
    }
}

