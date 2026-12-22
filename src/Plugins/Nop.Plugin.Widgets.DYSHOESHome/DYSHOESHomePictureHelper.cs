using Nop.Core.Infrastructure;
using Nop.Plugin.Widgets.DYSHOESHome.Domain;
using Nop.Services.Media;

namespace Nop.Plugin.Widgets.DYSHOESHome;

public static class DYSHOESHomePictureHelper
{
    public const string PluginImagesBasePath = "/Plugins/Widgets.DYSHOESHome/Content/images";

    public static async Task<string> ResolveCardPictureUrlAsync(
        ContentCard item,
        IPictureService pictureService,
        INopFileProvider fileProvider)
    {
        if (item is null)
            return string.Empty;

        if (item.PictureId > 0)
        {
            var uploadedUrl = await pictureService.GetPictureUrlAsync(item.PictureId);
            if (!string.IsNullOrWhiteSpace(uploadedUrl))
                return uploadedUrl;
        }

        foreach (var candidate in GetCandidatePaths(item))
        {
            if (WebPathExists(fileProvider, candidate))
                return candidate;
        }

        return await pictureService.GetDefaultPictureUrlAsync() ?? string.Empty;
    }

    public static IEnumerable<string> GetCandidatePaths(ContentCard item)
    {
        if (!string.IsNullOrWhiteSpace(item.ImagePath))
            yield return NormalizeWebPath(item.ImagePath);

        var titleFallback = DYSHOESHomeContentHelper.ResolveFallbackPictureUrl(item.Title, null);
        if (!string.IsNullOrWhiteSpace(titleFallback))
            yield return NormalizeWebPath(titleFallback);

        var pluginFallback = ResolvePluginCategoryFallback(item.Title);
        if (!string.IsNullOrWhiteSpace(pluginFallback))
            yield return pluginFallback;
    }

    public static string MigrateLegacyImagePaths(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
            return json;

        var migrated = json
            .Replace("/Themes/DYSHOES/Content/images/", $"{PluginImagesBasePath}/", StringComparison.OrdinalIgnoreCase)
            .Replace("cat-topuklu.svg", "cat-topuklu.jpg", StringComparison.OrdinalIgnoreCase)
            .Replace("cat-spor.svg", "cat-spor.jpg", StringComparison.OrdinalIgnoreCase)
            .Replace("cat-loafer.svg", "cat-loafer.jpg", StringComparison.OrdinalIgnoreCase)
            .Replace("cat-sandalet.svg", "cat-sandalet.jpg", StringComparison.OrdinalIgnoreCase)
            .Replace("cat-terlik.svg", "cat-terlik.jpg", StringComparison.OrdinalIgnoreCase)
            .Replace("cat-bot.svg", "cat-bot.jpg", StringComparison.OrdinalIgnoreCase);

        return migrated;
    }

    public static string ResolvePluginCategoryFallback(string title)
    {
        var key = (title ?? string.Empty).Trim().ToLowerInvariant();

        // Circular category tiles (exact / short titles)
        if (key is "topuklu")
            return $"{PluginImagesBasePath}/tile-topuklu.png";
        if (key is "babet")
            return $"{PluginImagesBasePath}/tile-babet.png";
        if (key is "loafer")
            return $"{PluginImagesBasePath}/tile-loafer.png";
        if (key is "sandalet")
            return $"{PluginImagesBasePath}/tile-sandalet.png";
        if (key is "terlik")
            return $"{PluginImagesBasePath}/tile-terlik.png";
        if (key is "sneakers" or "sneaker")
            return $"{PluginImagesBasePath}/tile-sneakers.png";
        if (key is "çanta" or "canta")
            return $"{PluginImagesBasePath}/tile-canta.png";

        // Wide category banners
        if (key.Contains("topuklu"))
            return $"{PluginImagesBasePath}/cat-topuklu.jpg";
        if (key.Contains("günlük") || key.Contains("gunluk") || key.Contains("spor") || key.Contains("sneaker"))
            return $"{PluginImagesBasePath}/cat-gunluk.jpg";
        if (key.Contains("sandalet"))
            return $"{PluginImagesBasePath}/cat-sandalet.jpg";
        if (key.Contains("bot") || key.Contains("çizme") || key.Contains("cizme"))
            return $"{PluginImagesBasePath}/cat-bot.jpg";

        return string.Empty;
    }

    public static string NormalizeWebPath(string path)
    {
        var normalized = path.Trim().Replace('\\', '/');
        if (normalized.StartsWith("~/", StringComparison.Ordinal))
            normalized = normalized[1..];

        return normalized;
    }

    public static bool WebPathExists(INopFileProvider fileProvider, string webPath)
    {
        if (string.IsNullOrWhiteSpace(webPath))
            return false;

        var path = NormalizeWebPath(webPath).TrimStart('/');
        var webRootPath = path.Replace('/', Path.DirectorySeparatorChar);
        if (fileProvider.FileExists(fileProvider.GetAbsolutePath(webRootPath)))
            return true;

        // Themes and plugin assets live beside wwwroot in the application root.
        return fileProvider.FileExists(fileProvider.MapPath($"~/{path}"));
    }
}


