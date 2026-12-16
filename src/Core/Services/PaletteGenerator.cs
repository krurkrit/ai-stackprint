// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;

namespace AiStackprint.Services;

/// <summary>
/// Chart colors past the palette, by formula in OKLCH (<see cref="ChartColors"/>). Colors form an endless run anchored on a base color: color 0
/// is the base itself, exactly, and color i depends only on i and the settings, never on how many a chart needs, so slot N keeps its color
/// however many series there are. The modes that split a range (hue step, arc span, ramp, combined) split it into
/// <see cref="ChartColors.PerRound"/> colors; each later round falls halfway between the colors before it (then a quarter, three quarters…).
/// Lightness is kept in 0 to 1 and chroma within what sRGB can show (<see cref="Oklch.Fit"/>).
/// </summary>
public static class PaletteGenerator
{
    /// <summary>The golden angle in degrees: hues that never repeat and stay apart however many there are.</summary>
    public const double Golden = 137.507764;

    /// <summary>The lightness and chroma a phase-shifted loop's later rounds stay within (they turn back at each end): colors, not white or gray.</summary>
    private const double LowLightness = .3, HighLightness = .9, LowChroma = .04, HighChroma = .3;

    /// <summary>Whether <paramref name="g"/> makes colors past the palette (any mode but <see cref="ChartColors.Gray"/>).</summary>
    public static bool Generates(ChartColors g) => g.Mode != ChartColors.Gray && ChartColors.Modes.Contains(g.Mode);

    /// <summary>
    /// The colors of the first <paramref name="total"/> chart slots: the palette, then (when <see cref="Generates"/>) the run anchored on the
    /// palette's first color from color P on (slot k is color k−1; the palette stands in for colors 0 to P−1), less any equal to a palette
    /// color, so a generated color copied into the palette is not shown twice.
    /// </summary>
    public static uint[] Slots(IReadOnlyList<uint> palette, ChartColors g, int total)
    {
        if (palette.Count == 0 || !Generates(g) || palette.Count >= total)
        {
            return [.. palette.Take(total)];
        }

        var slots = new List<uint>(total);
        slots.AddRange(palette);
        var mine = palette.Select(c => c | 0xFF000000).ToHashSet();
        var skips = mine.Count;   // a formula that makes the same color over and over would skip it forever: past this many skips, keep it
        var (l0, c0, h0) = Oklch.From(palette[0] | 0xFF000000);
        var i = palette.Count;
        while (slots.Count < total)
        {
            var c = At(i++, l0, c0, h0, g);
            if (!mine.Contains(c) || skips-- <= 0)
            {
                slots.Add(c);
            }
        }

        return [.. slots];
    }

    /// <summary>The first <paramref name="n"/> colors of the run from <paramref name="baseArgb"/> in mode <see cref="ChartColors.Mode"/>; color 0 is the base, opaque.</summary>
    public static uint[] Generate(uint baseArgb, int n, ChartColors g)
    {
        var colors = new uint[Math.Max(n, 0)];
        if (colors.Length == 0)
        {
            return colors;
        }

        var first = baseArgb | 0xFF000000;
        var (l0, c0, h0) = Oklch.From(first);
        colors[0] = first;
        for (var i = 1; i < colors.Length; i++)
        {
            colors[i] = At(i, l0, c0, h0, g);
        }

        return colors;
    }

    /// <summary>
    /// The round color <paramref name="i"/> is in: 0 for the first <see cref="ChartColors.PerRound"/>, then 1, 2… (the hue wheel draws later
    /// rounds further in). Golden angle has no rounds: always 0.
    /// </summary>
    public static int Round(int i, ChartColors g)
    {
        var k = Math.Max(g.PerRound, 1);
        return g.Mode switch
        {
            ChartColors.PhaseLoop or ChartColors.HueStep => i / k,
            ChartColors.ArcSpan or ChartColors.Ramp or ChartColors.Combined => i < k ? 0 : 1 + (i - k) / Math.Max(k - 1, 1),
            _ => 0
        };
    }

    private static uint At(int i, double l0, double c0, double h0, ChartColors g)
    {
        var (l, c, h) = Lch(i, l0, c0, h0, g);
        return Oklch.Fit(Math.Clamp(l, 0, 1), Math.Max(c, 0), ((h % 360) + 360) % 360);
    }

    /// <summary>Lightness, chroma and hue of color <paramref name="i"/>, before the clamps.</summary>
    private static (double L, double C, double H) Lch(int i, double l0, double c0, double h0, ChartColors g)
    {
        var k = Math.Max(g.PerRound, 1);
        switch (g.Mode)
        {
            case ChartColors.PhaseLoop:
                {
                    int r = i / k, m = i % k;
                    var h = h0 + 360.0 / k * (m + Halves(r));
                    return r == 0 ? (l0, c0, h) : (Bounce(l0 + g.LightnessStep * r, LowLightness, HighLightness), Bounce(c0 + g.ChromaStep * r, LowChroma, HighChroma), h);
                }

            case ChartColors.GoldenAngle:
                return (l0 + g.LightnessStep * (i % 2), c0, h0 + i * Golden);
            case ChartColors.HueStep:
                return (l0, c0, h0 + 360.0 / k * (i % k + Halves(i / k)));
            case ChartColors.ArcSpan:
                return (l0, c0, h0 + g.HueSpan * Along(i, k));
            case ChartColors.Ramp:
                {
                    var t = Along(i, k);
                    return (l0 + (g.LightnessEnd - l0) * t, c0 + (g.ChromaEnd - c0) * t, h0);
                }

            case ChartColors.Combined:
                {
                    var t = Along(i, k);
                    return (l0 + (g.LightnessEnd - l0) * t, c0 + (g.ChromaEnd - c0) * t, h0 + g.HueSpan * t);
                }

            default:
                return (l0, c0, h0);
        }
    }

    /// <summary>
    /// How far along from the first color to the end values color <paramref name="i"/> is (0 to 1): the first <paramref name="k"/> colors
    /// split the way evenly, from 0 to 1; each later round falls between them (halfway, then a quarter of the way, three quarters…).
    /// </summary>
    private static double Along(int i, int k)
    {
        var d = Math.Max(k - 1, 1);
        if (i < k)
        {
            return (double)i / d;
        }

        var q = i - k;
        return (q % d + Halves(1 + q / d)) / d;
    }

    /// <summary>
    /// <paramref name="x"/> kept in <paramref name="low"/> to <paramref name="high"/> by turning back at each end, as a ball between two walls:
    /// a step added every round goes up and down again, never on to white, black or gray.
    /// </summary>
    private static double Bounce(double x, double low, double high)
    {
        var span = high - low;
        var y = ((x - low) % (2 * span) + 2 * span) % (2 * span);
        return low + (y <= span ? y : 2 * span - y);
    }

    /// <summary>Where round <paramref name="r"/> falls between the steps of the first: 0, ½, ¼, ¾, ⅛, ⅝… (each round splits the gaps the ones before left).</summary>
    private static double Halves(int r)
    {
        double v = 0, f = .5;
        for (; r > 0; r >>= 1, f /= 2)
        {
            if ((r & 1) != 0)
            {
                v += f;
            }
        }

        return v;
    }
}
