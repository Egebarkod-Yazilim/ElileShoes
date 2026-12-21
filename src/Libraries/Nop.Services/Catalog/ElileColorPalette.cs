using System.Globalization;
using System.Linq;

namespace Nop.Services.Catalog;

/// <summary>
/// Solid swatch colors for shoe color names. Trendyol sends the color name; the circle shows that color.
/// </summary>
public static class ElileColorPalette
{
    private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");

    private static readonly Dictionary<string, string> Colors = new(StringComparer.Create(Turkish, true))
    {
        ["siyah"] = "#2b2b2b",
        ["beyaz"] = "#f7f4ef",
        ["ekru"] = "#efe4d2",
        ["krem"] = "#f3e6cf",
        ["bej"] = "#d9c4a3",
        ["nude"] = "#e4cbb8",
        ["taba"] = "#a56b45",
        ["camel"] = "#c4a574",
        ["kahve"] = "#6b4226",
        ["kahverengi"] = "#6b4226",
        ["vizon"] = "#9a8b7a",
        ["gri"] = "#8e8e8e",
        ["antrasit"] = "#4a4e52",
        ["lacivert"] = "#243e66",
        ["mavi"] = "#3e6f99",
        ["petrol"] = "#1f4f5b",
        ["turkuaz"] = "#3aa8b0",
        ["yeşil"] = "#3f6b4c",
        ["yesil"] = "#3f6b4c",
        ["haki"] = "#6d6a45",
        ["mint"] = "#b7d5c8",
        ["kırmızı"] = "#9a3030",
        ["kirmizi"] = "#9a3030",
        ["bordo"] = "#6e2430",
        ["pembe"] = "#e4b4c2",
        ["pudra"] = "#e7cfc6",
        ["fuşya"] = "#c44b78",
        ["fusya"] = "#c44b78",
        ["mor"] = "#6d4c7a",
        ["lila"] = "#c8b6d6",
        ["sarı"] = "#e2c15a",
        ["sari"] = "#e2c15a",
        ["hardal"] = "#c6a03a",
        ["turuncu"] = "#d47a3a",
        ["gold"] = "#c4a265",
        ["altın"] = "#c4a265",
        ["gümüş"] = "#b7b7b7",
        ["gumus"] = "#b7b7b7",
        ["leopar"] = "#8a5a32",
        ["capicino"] = "#a67c5d",
        ["cappuccino"] = "#a67c5d",
        ["kapuçino"] = "#a67c5d",
        ["kapucino"] = "#a67c5d"
    };

    public static string HexFor(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            return "#cfc6bc";

        var key = name.Trim().ToLower(Turkish);
        if (Colors.TryGetValue(key, out var hex))
            return hex;

        var first = key.Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();
        if (!string.IsNullOrEmpty(first) && Colors.TryGetValue(first, out hex))
            return hex;

        foreach (var pair in Colors)
        {
            if (key.Contains(pair.Key, StringComparison.CurrentCultureIgnoreCase))
                return pair.Value;
        }

        var hue = Math.Abs(key.GetHashCode()) % 360;
        return $"hsl({hue} 28% 42%)";
    }
}
