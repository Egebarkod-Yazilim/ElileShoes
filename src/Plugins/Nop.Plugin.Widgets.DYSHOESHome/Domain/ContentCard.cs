namespace Nop.Plugin.Widgets.DYSHOESHome.Domain;

/// <summary>
/// Reusable homepage content card (collection, promo, feature).
/// </summary>
public class ContentCard
{
    public int PictureId { get; set; }

    public int MobilePictureId { get; set; }

    public string ImagePath { get; set; } = string.Empty;

    public int VideoDownloadId { get; set; }

    public string Title { get; set; } = string.Empty;

    public string Subtitle { get; set; } = string.Empty;

    public string Text { get; set; } = string.Empty;

    public string LinkUrl { get; set; } = string.Empty;

    public string ButtonText { get; set; } = string.Empty;

    public bool IsPublished { get; set; } = true;

    public int DisplayOrder { get; set; }

    /// <summary>
    /// For wide banners: insert after product section index (-1 or 99 = end).
    /// </summary>
    public int InsertAfterIndex { get; set; } = -1;
}

