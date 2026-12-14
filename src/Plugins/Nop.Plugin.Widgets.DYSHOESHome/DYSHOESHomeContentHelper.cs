using System.Text.Json;
using Nop.Plugin.Widgets.DYSHOESHome.Domain;
using Nop.Plugin.Widgets.DYSHOESHome.Models;

namespace Nop.Plugin.Widgets.DYSHOESHome;

public static class DYSHOESHomeContentHelper
{
    public const int HeroBannerSlots = 6;
    public const int ProductSectionSlots = 10;
    public const int CategoryTileSlots = 8;
    public const int WideBannerSlots = 4;
    public const int CategoryBannerSlots = 4;

    public static readonly string[] ProductSourceOptions = ["Selected", "BestSellers", "Category", "Homepage", "Newest"];

    public static List<int> ParseProductIds(string csv) => (csv ?? string.Empty)
        .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
        .Select(value => int.TryParse(value, out var id) ? id : 0)
        .Where(id => id > 0).Distinct().Take(100).ToList();

    public static List<ContentCard> DeserializeCards(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
            return [];

        try
        {
            var cards = JsonSerializer.Deserialize<List<ContentCard>>(json) ?? [];
            return cards.Select(NormalizeCard).ToList();
        }
        catch
        {
            return [];
        }
    }

    public static string SerializeCards(IEnumerable<ContentCardModel> cards)
    {
        var list = (cards ?? [])
            .Where(c =>
                !string.IsNullOrWhiteSpace(c.Title) ||
                c.PictureId > 0 ||
                c.MobilePictureId > 0 ||
                c.VideoDownloadId > 0 ||
                !string.IsNullOrWhiteSpace(c.ImagePath) ||
                !string.IsNullOrWhiteSpace(c.LinkUrl) ||
                !string.IsNullOrWhiteSpace(c.Text))
            .Select((c, index) => new ContentCard
            {
                PictureId = c.PictureId,
                MobilePictureId = c.MobilePictureId,
                ImagePath = c.ImagePath?.Trim() ?? string.Empty,
                VideoDownloadId = c.VideoDownloadId,
                Title = c.Title?.Trim() ?? string.Empty,
                Subtitle = c.Subtitle?.Trim() ?? string.Empty,
                Text = c.Text?.Trim() ?? string.Empty,
                LinkUrl = c.LinkUrl?.Trim() ?? string.Empty,
                ButtonText = c.ButtonText?.Trim() ?? string.Empty,
                IsPublished = c.IsPublished,
                DisplayOrder = c.DisplayOrder > 0 ? c.DisplayOrder : index + 1,
                InsertAfterIndex = c.InsertAfterIndex
            })
            .OrderBy(c => c.DisplayOrder)
            .ToList();

        return JsonSerializer.Serialize(list);
    }

    public static List<ContentCardModel> ToModels(IEnumerable<ContentCard> cards, int slotCount)
    {
        var list = cards
            .OrderBy(c => c.DisplayOrder)
            .Select(c => new ContentCardModel
            {
                PictureId = c.PictureId,
                MobilePictureId = c.MobilePictureId,
                ImagePath = c.ImagePath,
                VideoDownloadId = c.VideoDownloadId,
                Title = c.Title,
                Subtitle = c.Subtitle,
                Text = c.Text,
                LinkUrl = c.LinkUrl,
                ButtonText = c.ButtonText,
                IsPublished = c.IsPublished,
                DisplayOrder = c.DisplayOrder,
                InsertAfterIndex = c.InsertAfterIndex
            })
            .ToList();

        while (list.Count < slotCount)
            list.Add(new ContentCardModel { DisplayOrder = list.Count + 1 });

        return list.Take(slotCount).ToList();
    }

    public static List<ProductSectionConfig> DeserializeProductSections(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
            return [];

        try
        {
            var sections = JsonSerializer.Deserialize<List<ProductSectionConfig>>(json) ?? [];
            return sections.Select(NormalizeProductSection).ToList();
        }
        catch
        {
            return [];
        }
    }

    public static string SerializeProductSections(IEnumerable<ProductSectionConfigModel> sections)
    {
        var list = (sections ?? [])
            .Where(s => s.Show || !string.IsNullOrWhiteSpace(s.Title))
            .Select((s, index) => new ProductSectionConfig
            {
                Show = s.Show,
                Title = s.Title?.Trim() ?? string.Empty,
                Eyebrow = string.IsNullOrWhiteSpace(s.Eyebrow) ? "Elile Shoes" : s.Eyebrow.Trim(),
                ProductSource = string.IsNullOrWhiteSpace(s.ProductSource) ? "BestSellers" : s.ProductSource.Trim(),
                ProductIds = ParseProductIds(s.ProductIdsCsv),
                CategoryId = s.CategoryId,
                CategorySlug = s.CategorySlug?.Trim() ?? string.Empty,
                CategoryName = s.CategoryName?.Trim() ?? string.Empty,
                ProductCount = s.ProductCount > 0 ? s.ProductCount : 20,
                SlidesPerView = s.SlidesPerView > 0 ? s.SlidesPerView : 5,
                ViewAllUrl = s.ViewAllUrl?.Trim() ?? string.Empty,
                ViewAllText = string.IsNullOrWhiteSpace(s.ViewAllText) ? "Tümünü gör" : s.ViewAllText.Trim(),
                DisplayOrder = s.DisplayOrder > 0 ? s.DisplayOrder : index + 1,
                PlaceBeforeNewsletter = s.PlaceBeforeNewsletter
            })
            .OrderBy(s => s.DisplayOrder)
            .ToList();

        return JsonSerializer.Serialize(list);
    }

    public static List<ProductSectionConfigModel> ToProductSectionModels(IEnumerable<ProductSectionConfig> sections, int slotCount)
    {
        var list = sections
            .OrderBy(s => s.DisplayOrder)
            .Select(s => new ProductSectionConfigModel
            {
                Show = s.Show,
                Title = s.Title,
                Eyebrow = s.Eyebrow,
                ProductSource = s.ProductSource,
                ProductIdsCsv = string.Join(',', s.ProductIds ?? []),
                CategoryId = s.CategoryId,
                CategorySlug = s.CategorySlug,
                CategoryName = s.CategoryName,
                ProductCount = s.ProductCount > 0 ? s.ProductCount : 20,
                SlidesPerView = s.SlidesPerView > 0 ? s.SlidesPerView : 5,
                ViewAllUrl = s.ViewAllUrl,
                ViewAllText = s.ViewAllText,
                DisplayOrder = s.DisplayOrder,
                PlaceBeforeNewsletter = s.PlaceBeforeNewsletter
            })
            .ToList();

        while (list.Count < slotCount)
            list.Add(new ProductSectionConfigModel { DisplayOrder = list.Count + 1, Eyebrow = "Elile Shoes", ProductCount = 20, SlidesPerView = 5 });

        return list.Take(slotCount).ToList();
    }

    public static Dictionary<string, string> GetLocaleResources() => new()
    {
        ["Plugins.Widgets.DYSHOESHome.Admin.Hint"] = "Ana slider: Swiper widget. Tam sayfalar: Topics (AboutUs, HomepageText) ve /contactus. Bu ekran anasayfa bloklarını yönetir.",
        ["Plugins.Widgets.DYSHOESHome.Admin.Announcement"] = "Duyuru şeridi",
        ["Plugins.Widgets.DYSHOESHome.Admin.NewModels"] = "Yeni eklenen modeller carousel",
        ["Plugins.Widgets.DYSHOESHome.Admin.PromoBanners"] = "Kampanya / ara bannerlar",
        ["Plugins.Widgets.DYSHOESHome.Admin.Features"] = "Öne çıkan özellikler",
        ["Plugins.Widgets.DYSHOESHome.Admin.ProductsHeading"] = "Ürün bölümü başlığı",
        ["Plugins.Widgets.DYSHOESHome.Admin.AboutContact"] = "Hakkımızda & iletişim kutuları",
        ["Plugins.Widgets.DYSHOESHome.ShowAnnouncement"] = "Duyuru şeridini göster",
        ["Plugins.Widgets.DYSHOESHome.AnnouncementText"] = "Duyuru metni",
        ["Plugins.Widgets.DYSHOESHome.AnnouncementLinkUrl"] = "Duyuru linki",
        ["Plugins.Widgets.DYSHOESHome.AnnouncementBackgroundColor"] = "Arka plan rengi",
        ["Plugins.Widgets.DYSHOESHome.AnnouncementTextColor"] = "Yazı rengi",
        ["Plugins.Widgets.DYSHOESHome.AnnouncementSpeedSeconds"] = "Kayma hızı (sn)",
        ["Plugins.Widgets.DYSHOESHome.ShowCollections"] = "Koleksiyonları göster",
        ["Plugins.Widgets.DYSHOESHome.CollectionsTitle"] = "Koleksiyon başlığı",
        ["Plugins.Widgets.DYSHOESHome.ShowPromoBanners"] = "Kampanya bannerlarını göster",
        ["Plugins.Widgets.DYSHOESHome.ShowFeatures"] = "Özellikleri göster",
        ["Plugins.Widgets.DYSHOESHome.FeaturesTitle"] = "Özellikler başlığı",
        ["Plugins.Widgets.DYSHOESHome.ShowProductsHeading"] = "Ürün başlığını göster",
        ["Plugins.Widgets.DYSHOESHome.ProductsTitle"] = "Ürünler başlığı",
        ["Plugins.Widgets.DYSHOESHome.ProductsSubtitle"] = "Ürünler alt metni",
        ["Plugins.Widgets.DYSHOESHome.ShowAboutTeaser"] = "Hakkımızda kutusunu göster",
        ["Plugins.Widgets.DYSHOESHome.AboutTitle"] = "Hakkımızda başlık",
        ["Plugins.Widgets.DYSHOESHome.AboutText"] = "Hakkımızda metin",
        ["Plugins.Widgets.DYSHOESHome.AboutPictureId"] = "Hakkımızda görsel",
        ["Plugins.Widgets.DYSHOESHome.AboutButtonText"] = "Hakkımızda buton",
        ["Plugins.Widgets.DYSHOESHome.AboutButtonUrl"] = "Hakkımızda URL",
        ["Plugins.Widgets.DYSHOESHome.ShowContactTeaser"] = "İletişim kutusunu göster",
        ["Plugins.Widgets.DYSHOESHome.ContactTitle"] = "İletişim başlık",
        ["Plugins.Widgets.DYSHOESHome.ContactText"] = "İletişim metin",
        ["Plugins.Widgets.DYSHOESHome.ContactButtonText"] = "İletişim buton",
        ["Plugins.Widgets.DYSHOESHome.ContactButtonUrl"] = "İletişim URL",
        ["Plugins.Widgets.DYSHOESHome.ShowNewModelsCarousel"] = "Yeni modeller carousel göster",
        ["Plugins.Widgets.DYSHOESHome.NewModelsTitle"] = "Carousel başlığı",
        ["Plugins.Widgets.DYSHOESHome.NewModelsEyebrow"] = "Üst etiket",
        ["Plugins.Widgets.DYSHOESHome.NewModelsViewAllText"] = "Tümünü gör metni",
        ["Plugins.Widgets.DYSHOESHome.NewModelsCategoryId"] = "Kategori ID (opsiyonel)",
        ["Plugins.Widgets.DYSHOESHome.NewModelsCategoryName"] = "Kategori adı",
        ["Plugins.Widgets.DYSHOESHome.NewModelsCategorySlug"] = "Kategori slug (SEO)",
        ["Plugins.Widgets.DYSHOESHome.Card.PictureId"] = "Görsel",
        ["Plugins.Widgets.DYSHOESHome.Card.PictureHint"] = "Dosya yükleyin veya medya kütüphanesinden seçin. Yüklenen görsel önceliklidir.",
        ["Plugins.Widgets.DYSHOESHome.Card.ImagePath"] = "Alternatif görsel URL",
        ["Plugins.Widgets.DYSHOESHome.Card.ImagePathHint"] = "İsteğe bağlı: harici link veya tema yolu. Yükleme yapılmadığında kullanılır.",
        ["Plugins.Widgets.DYSHOESHome.Card.VideoDownloadId"] = "Video dosyası",
        ["Plugins.Widgets.DYSHOESHome.Card.Title"] = "Başlık",
        ["Plugins.Widgets.DYSHOESHome.Card.Subtitle"] = "Alt başlık",
        ["Plugins.Widgets.DYSHOESHome.Card.Text"] = "Metin",
        ["Plugins.Widgets.DYSHOESHome.Card.LinkUrl"] = "Link URL",
        ["Plugins.Widgets.DYSHOESHome.Card.ButtonText"] = "Buton metni",
        ["Plugins.Widgets.DYSHOESHome.Card.IsPublished"] = "Yayında",
        ["Plugins.Widgets.DYSHOESHome.Card.DisplayOrder"] = "Sıra",
        ["Plugins.Widgets.DYSHOESHome.Card.InsertAfterIndex"] = "Ürün bölümü sonrası (0-based, -1=son)",
        ["Plugins.Widgets.DYSHOESHome.Admin.DYSHOESLayout"] = "DYSHOES anasayfa düzeni",
        ["Plugins.Widgets.DYSHOESHome.UseDYSHOESHomepageLayout"] = "DYSHOES düzenini kullan",
        ["Plugins.Widgets.DYSHOESHome.Admin.HeroBanners"] = "Üst hero bannerlar",
        ["Plugins.Widgets.DYSHOESHome.ShowHeroBanners"] = "Hero bannerları göster",
        ["Plugins.Widgets.DYSHOESHome.Admin.ProductSections"] = "Ürün carousel bölümleri",
        ["Plugins.Widgets.DYSHOESHome.Admin.CategoryTiles"] = "Kategori ikonları",
        ["Plugins.Widgets.DYSHOESHome.ShowCategoryTiles"] = "Kategori ikonlarını göster",
        ["Plugins.Widgets.DYSHOESHome.Admin.WideBanners"] = "Tam genişlik bannerlar",
        ["Plugins.Widgets.DYSHOESHome.Admin.CategoryBanners"] = "2'li kategori bannerları",
        ["Plugins.Widgets.DYSHOESHome.ShowCategoryBanners"] = "Kategori bannerlarını göster",
        ["Plugins.Widgets.DYSHOESHome.CategoryBannersInsertAfterIndex"] = "Ürün bölümü sonrası (0-based)",
        ["Plugins.Widgets.DYSHOESHome.Admin.Newsletter"] = "Bülten kayıt",
        ["Plugins.Widgets.DYSHOESHome.ShowNewsletter"] = "Bülten bloğunu göster",
        ["Plugins.Widgets.DYSHOESHome.NewsletterTitle"] = "Bülten başlığı",
        ["Plugins.Widgets.DYSHOESHome.NewsletterText"] = "Bülten açıklama metni",
        ["Plugins.Widgets.DYSHOESHome.ProductSection.Show"] = "Göster",
        ["Plugins.Widgets.DYSHOESHome.ProductSection.Title"] = "Başlık",
        ["Plugins.Widgets.DYSHOESHome.ProductSection.Eyebrow"] = "Üst etiket",
        ["Plugins.Widgets.DYSHOESHome.ProductSection.ProductSource"] = "Ürün kaynağı",
        ["Plugins.Widgets.DYSHOESHome.ProductSection.CategoryId"] = "Kategori ID",
        ["Plugins.Widgets.DYSHOESHome.ProductSection.CategorySlug"] = "Kategori slug",
        ["Plugins.Widgets.DYSHOESHome.ProductSection.CategoryName"] = "Kategori adı",
        ["Plugins.Widgets.DYSHOESHome.ProductSection.ProductCount"] = "Ürün sayısı",
        ["Plugins.Widgets.DYSHOESHome.ProductSection.SlidesPerView"] = "Satırda ürün sayısı",
        ["Plugins.Widgets.DYSHOESHome.ProductSection.ViewAllUrl"] = "Tümünü gör URL",
        ["Plugins.Widgets.DYSHOESHome.ProductSection.ViewAllText"] = "Tümünü gör metni",
        ["Plugins.Widgets.DYSHOESHome.ProductSection.DisplayOrder"] = "Sıra",
        ["Plugins.Widgets.DYSHOESHome.ProductSection.PlaceBeforeNewsletter"] = "Bültenin hemen üstünde göster"
    };

    public const string LoaferSectionTitle = "Sezon Finali - ☀️ Zamansız: Yeni Loafer Modelleri";

    public static ProductSectionConfig CreateLoaferSection(int displayOrder = 7)
    {
        return new ProductSectionConfig
        {
            Show = true,
            Title = LoaferSectionTitle,
            Eyebrow = string.Empty,
            ProductSource = "Category",
            CategoryId = 9,
            CategorySlug = "loafer-babet",
            CategoryName = "Loafer & Babet",
            ProductCount = 20,
            SlidesPerView = 5,
            ViewAllUrl = "/loafer-babet",
            ViewAllText = "Tümünü gör",
            DisplayOrder = displayOrder,
            PlaceBeforeNewsletter = true
        };
    }

    public static bool HasLoaferSection(IEnumerable<ProductSectionConfig> sections)
    {
        return sections.Any(s =>
            string.Equals(s.CategorySlug, "loafer", StringComparison.OrdinalIgnoreCase)
            || string.Equals(s.CategorySlug, "loafer-babet", StringComparison.OrdinalIgnoreCase)
            || (s.Title?.Contains("Yeni Loafer", StringComparison.OrdinalIgnoreCase) ?? false));
    }

    public static List<ProductSectionConfig> EnsureLoaferSection(IList<ProductSectionConfig> sections)
    {
        var list = sections?.ToList() ?? [];
        if (HasLoaferSection(list))
            return list;

        var displayOrder = list.Count == 0 ? 7 : list.Max(s => s.DisplayOrder) + 1;
        list.Add(CreateLoaferSection(displayOrder));
        return list;
    }

    /// <summary>
    /// Fills missing ImagePath values on category tiles from defaults (by title).
    /// </summary>
    public static string EnsureCategoryTileImages(string existingJson, string defaultsJson)
    {
        var existing = DeserializeCards(existingJson);
        var defaults = DeserializeCards(defaultsJson);
        if (existing.Count == 0)
            return string.IsNullOrWhiteSpace(defaultsJson) ? "[]" : defaultsJson;

        var byTitle = defaults
            .Where(d => !string.IsNullOrWhiteSpace(d.Title) && !string.IsNullOrWhiteSpace(d.ImagePath))
            .GroupBy(d => d.Title.Trim(), StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First().ImagePath, StringComparer.OrdinalIgnoreCase);

        foreach (var card in existing)
        {
            if (card.PictureId > 0 || !string.IsNullOrWhiteSpace(card.ImagePath))
                continue;

            if (!string.IsNullOrWhiteSpace(card.Title) && byTitle.TryGetValue(card.Title.Trim(), out var path))
                card.ImagePath = path;
            else
            {
                var fallback = DYSHOESHomePictureHelper.ResolvePluginCategoryFallback(card.Title);
                if (!string.IsNullOrWhiteSpace(fallback))
                    card.ImagePath = fallback;
            }
        }

        return JsonSerializer.Serialize(existing);
    }

    public const string AboutFallbackPictureUrl = "/Plugins/Widgets.DYSHOESHome/Content/images/about-atelier.svg";

    public static string ResolveFallbackPictureUrl(string title, string imagePath = null)
    {
        if (!string.IsNullOrWhiteSpace(imagePath))
            return NormalizeLegacyImagePath(imagePath.Trim());

        var pluginFallback = DYSHOESHomePictureHelper.ResolvePluginCategoryFallback(title);
        if (!string.IsNullOrWhiteSpace(pluginFallback))
            return pluginFallback;

        return (title ?? string.Empty).Trim() switch
        {
            "Kadın" => $"{DYSHOESHomePictureHelper.PluginImagesBasePath}/collection-women.svg",
            "Erkek" => $"{DYSHOESHomePictureHelper.PluginImagesBasePath}/collection-men.svg",
            "Çocuk" => $"{DYSHOESHomePictureHelper.PluginImagesBasePath}/collection-kids.svg",
            "Outlet" => $"{DYSHOESHomePictureHelper.PluginImagesBasePath}/collection-outlet.svg",
            "Yeni sezon" => $"{DYSHOESHomePictureHelper.PluginImagesBasePath}/promo-season.svg",
            "Spor çizgi" => $"{DYSHOESHomePictureHelper.PluginImagesBasePath}/promo-sport.svg",
            _ => string.Empty
        };
    }

    public static string NormalizeLegacyImagePath(string imagePath)
    {
        return DYSHOESHomePictureHelper.MigrateLegacyImagePaths(imagePath);
    }

    public static string NormalizeText(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return value ?? string.Empty;

        return value
            .Replace("Ã¼", "ü")
            .Replace("Ãœ", "Ü")
            .Replace("Ä±", "ı")
            .Replace("Ä°", "İ")
            .Replace("Ã§", "ç")
            .Replace("Ã‡", "Ç")
            .Replace("Ã¶", "ö")
            .Replace("Ã–", "Ö")
            .Replace("ÅŸ", "ş")
            .Replace("Åž", "Ş")
            .Replace("ÄŸ", "ğ")
            .Replace("Äž", "Ğ")
            .Replace("Â·", "·")
            .Replace("â€“", "-")
            .Replace("â€”", "-")
            .Replace("â—†", "◆")
            .Replace("â˜€ï¸", "☀️")
            .Replace("Â©", "©")
            .Replace("Â", string.Empty);
    }

    private static ContentCard NormalizeCard(ContentCard card)
    {
        return new ContentCard
        {
            PictureId = card.PictureId,
            MobilePictureId = card.MobilePictureId,
            ImagePath = NormalizeText(card.ImagePath),
            VideoDownloadId = card.VideoDownloadId,
            Title = NormalizeText(card.Title),
            Subtitle = NormalizeText(card.Subtitle),
            Text = NormalizeText(card.Text),
            LinkUrl = NormalizeText(card.LinkUrl),
            ButtonText = NormalizeText(card.ButtonText),
            IsPublished = card.IsPublished,
            DisplayOrder = card.DisplayOrder,
            InsertAfterIndex = card.InsertAfterIndex
        };
    }

    private static ProductSectionConfig NormalizeProductSection(ProductSectionConfig section)
    {
        return new ProductSectionConfig
        {
            Show = section.Show,
            Title = NormalizeText(section.Title),
            Eyebrow = NormalizeText(section.Eyebrow),
            ProductSource = NormalizeText(section.ProductSource),
            ProductIds = (section.ProductIds ?? []).Where(id => id > 0).Distinct().Take(100).ToList(),
            CategoryId = section.CategoryId,
            CategorySlug = NormalizeText(section.CategorySlug),
            CategoryName = NormalizeText(section.CategoryName),
            ProductCount = section.ProductCount,
            SlidesPerView = section.SlidesPerView,
            ViewAllUrl = NormalizeText(section.ViewAllUrl),
            ViewAllText = NormalizeText(section.ViewAllText),
            DisplayOrder = section.DisplayOrder,
            PlaceBeforeNewsletter = section.PlaceBeforeNewsletter
        };
    }
}


