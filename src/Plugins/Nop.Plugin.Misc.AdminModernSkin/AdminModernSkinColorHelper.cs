namespace Nop.Plugin.Misc.AdminModernSkin;

public static class AdminModernSkinColorHelper
{
    public static string Normalize(string value, string fallback)
    {
        if (string.IsNullOrWhiteSpace(value))
            return fallback;

        var color = value.Trim();
        if (!color.StartsWith('#'))
            color = "#" + color;

        if (color.Length == 4)
        {
            // #abc -> #aabbcc
            color = $"#{color[1]}{color[1]}{color[2]}{color[2]}{color[3]}{color[3]}";
        }

        if (color.Length != 7)
            return fallback;

        for (var i = 1; i < 7; i++)
        {
            if (!Uri.IsHexDigit(color[i]))
                return fallback;
        }

        return color.ToLowerInvariant();
    }

    public static string MixTowardBlack(string hex, int percent)
        => $"color-mix(in srgb, {hex} {Math.Clamp(100 - percent, 1, 99)}%, #000)";

    public static string MixTowardWhite(string hex, int percent)
        => $"color-mix(in srgb, {hex} {Math.Clamp(100 - percent, 1, 99)}%, #fff)";
}
