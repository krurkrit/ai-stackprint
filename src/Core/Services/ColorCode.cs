// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Globalization;

namespace AiStackprint.Services;

/// <summary>
/// Reads a color code as typed or pasted: #RGB, #RRGGBB, #AARRGGBB (with or without #), rgb(r, g, b) and the CSS oklch(L C H) the app copies
/// (L as 0 to 1 or a percent, H with or without "deg"). The result is opaque: chart colors have no opacity.
/// </summary>
public static class ColorCode
{
    /// <summary>The color as opaque ARGB, or null when <paramref name="text"/> is not a color code.</summary>
    public static uint? Parse(string? text)
    {
        var t = text?.Trim() ?? "";
        if (t.Length == 0)
        {
            return null;
        }

        if (Inside(t, "oklch") is { } lch)
        {
            return Lch(lch);
        }

        if (Inside(t, "rgb") is { } rgb)
        {
            return Rgb(rgb);
        }

        return Hex(t.TrimStart('#'));
    }

    /// <summary>The words between "<paramref name="name"/>(" and ")", split at spaces, commas and a slash; null when the text is not that.</summary>
    private static string[]? Inside(string t, string name)
    {
        if (!t.StartsWith(name + "(", StringComparison.OrdinalIgnoreCase) || !t.EndsWith(')'))
        {
            return null;
        }

        return t[(name.Length + 1)..^1].Split([' ', ',', '/'], StringSplitOptions.RemoveEmptyEntries);
    }

    private static uint? Lch(string[] p)
    {
        if (p.Length < 3 || Number(p[0]) is not { } l || Number(p[1]) is not { } c || Number(p[2].Replace("deg", "", StringComparison.OrdinalIgnoreCase)) is not { } h)
        {
            return null;
        }

        l = p[0].EndsWith('%') ? l / 100 : l;
        c = p[1].EndsWith('%') ? c / 100 * .4 : c;   // CSS: 100% chroma is 0.4
        return Oklch.Fit(Math.Clamp(l, 0, 1), Math.Max(c, 0), ((h % 360) + 360) % 360);
    }

    private static uint? Rgb(string[] p)
    {
        if (p.Length < 3)
        {
            return null;
        }

        uint argb = 0xFF000000;
        for (var i = 0; i < 3; i++)
        {
            if (Number(p[i]) is not { } v || v < 0 || v > 255 || p[i].EndsWith('%'))
            {
                return null;
            }

            argb |= (uint)Math.Round(v) << (16 - 8 * i);
        }

        return argb;
    }

    private static uint? Hex(string h)
    {
        if (h.Length == 3)
        {
            h = string.Concat(h.Select(ch => new string(ch, 2)));
        }

        if (h.Length is not (6 or 8) || !uint.TryParse(h, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var v))
        {
            return null;
        }

        return v | 0xFF000000;   // #AARRGGBB: the alpha dropped
    }

    /// <summary>A number in invariant culture, a trailing % left out.</summary>
    private static double? Number(string s) =>
        double.TryParse(s.TrimEnd('%'), NumberStyles.Float, CultureInfo.InvariantCulture, out var v) ? v : null;
}
