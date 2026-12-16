// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using AiStackprint.Services;

using Avalonia.Media;

namespace AiStackprint.Ui;

/// <summary>Chart colors: the built-in palettes, each theme's palette, and the slots made from them (the palette, then generated colors).</summary>
internal static partial class Theme
{
    /// <summary>Slots made at once with a generator mode, so charts rarely make more while they draw (each new one is a change to both theme dictionaries).</summary>
    private const int MadeAtOnce = 64;

    /// <summary>A chart color: the exact hex, and its OKLCH rounded (L to .01, C to .001, H to 1°); ThemeTests keeps the two in step.</summary>
    public sealed record ChartColor(string Hex, double Lightness, double Chroma, double Hue);

    /// <summary>
    /// The built-in chart palette: 8 series colors per theme (light on #F8F9FA, dark on #262626), until the user sets their own (<see cref="ChartPalette"/>).
    /// Slot N is series N: a chart takes them in order and never reorders or cycles them; past the palette the generator mode decides
    /// (<see cref="Slots"/>; by default "Other" in muted gray). Light slot 5 is 3.1:1 on the card: never text.
    /// </summary>
    public static readonly ChartColor[] LightChart =
    [
        new("#1958BB", .48, .169, 260), new("#994403", .49, .131, 49), new("#056A3E", .46, .109, 156), new("#7C4096", .48, .144, 315),
        new("#BC8302", .65, .135, 78), new("#058292", .56, .095, 210), new("#C02658", .53, .190, 8), new("#747D00", .56, .127, 115)
    ];

    public static readonly ChartColor[] DarkChart =
    [
        new("#F7791A", .71, .180, 50), new("#42ACFF", .72, .154, 246), new("#42DC9A", .80, .159, 160), new("#C888E3", .72, .144, 315),
        new("#F8C739", .85, .158, 88), new("#45C5CE", .76, .110, 202), new("#FC647B", .70, .186, 14), new("#ADBE5A", .77, .127, 118)
    ];

    /// <summary>
    /// The chart slots made so far in each theme: the palette, then generated ones (<see cref="PaletteGenerator.Slots"/>). Set by
    /// <see cref="Appearance"/>; a generator mode has no last slot, so more are made when a chart asks for one (<see cref="SlotKey"/>).
    /// </summary>
    private static Color[] _lightSlots = [.. LightChart.Select(c => C(c.Hex))], _darkSlots = [.. DarkChart.Select(c => C(c.Hex))];

    /// <summary>The settings the slots come from, and the theme dictionaries their keys are in (more are added there as slots are made).</summary>
    private static Settings? _applied;
    private static Avalonia.Controls.ResourceDictionary? _lightKeys, _darkKeys;

    /// <summary>A theme's chart palette: the user's (<see cref="ThemeColors.Chart"/>, colors that cannot be read left out) or the built-in eight.</summary>
    public static Color[] ChartPalette(bool dark, ThemeColors o)
    {
        var mine = (o.Chart ?? []).Select(ParseHex).OfType<Color>().Select(c => Color.FromRgb(c.R, c.G, c.B)).ToArray();
        return mine.Length > 0 ? mine : [.. (dark ? DarkChart : LightChart).Select(c => C(c.Hex))];
    }

    /// <summary>The first <paramref name="total"/> chart slots' colors in a theme, from these settings: the palette, then the generated ones.</summary>
    public static Color[] Slots(bool dark, Settings s, int total) =>
        [.. PaletteGenerator.Slots([.. ChartPalette(dark, dark ? s.Dark : s.Light).Select(c => c.ToUInt32())], s.ChartColors, total).Select(Color.FromUInt32)];

    /// <summary>
    /// The color + offers for the slot after a theme's palette: the color that slot gets now, or with "Other in gray" the golden-angle color
    /// there (a gray would be no help).
    /// </summary>
    public static Color NextColor(bool dark, Settings s)
    {
        var palette = ChartPalette(dark, dark ? s.Dark : s.Light);
        var g = PaletteGenerator.Generates(s.ChartColors) ? s.ChartColors : new ChartColors { Mode = ChartColors.GoldenAngle, LightnessStep = s.ChartColors.LightnessStep };
        var next = PaletteGenerator.Slots([.. palette.Select(c => c.ToUInt32())], g, palette.Length + 1);
        return Color.FromUInt32(next[^1]);
    }

    /// <summary>The resource key of chart slot <paramref name="slot"/> (1 to <see cref="W.ChartSlots"/>), made with its color in both themes if it is new.</summary>
    internal static string SlotKey(int slot)
    {
        if (slot > _lightSlots.Length && _applied != null)
        {
            var from = _lightSlots.Length;
            var total = Math.Max(slot, from * 2);   // a few at a time: a chart asks for its slots in order
            _lightSlots = Slots(false, _applied, total);
            _darkSlots = Slots(true, _applied, total);
            for (var i = from + 1; i <= total; i++)
            {
                _lightKeys?[$"Ap.Chart.{i}"] = B(_lightSlots[i - 1]);
                _darkKeys?[$"Ap.Chart.{i}"] = B(_darkSlots[i - 1]);
            }
        }

        return $"Ap.Chart.{slot}";
    }

    /// <summary>
    /// A theme with fewer slots than the other (a shorter palette, "Other in gray") gets colors up to <paramref name="count"/>, so a series is never
    /// gray in one theme only: the built-in color of each slot to 8, then golden-angle colors from its first.
    /// </summary>
    private static Color[] Padded(bool dark, Color[] slots, int count)
    {
        if (slots.Length >= count || slots.Length == 0)
        {
            return slots;
        }

        var golden = PaletteGenerator.Generate(slots[0].ToUInt32(), count, new ChartColors { Mode = ChartColors.GoldenAngle });
        var builtIn = dark ? DarkChart : LightChart;
        return [.. slots, .. Enumerable.Range(slots.Length, count - slots.Length).Select(i => i < builtIn.Length ? C(builtIn[i].Hex) : Color.FromUInt32(golden[i]))];
    }

    /// <summary>The color of chart slot <paramref name="slot"/> (from 1) in a theme as now set; past the last, the muted gray of "Other".</summary>
    public static Color Chart(bool dark, int slot)
    {
        if (slot >= 1 && slot <= W.ChartSlots)
        {
            SlotKey(slot);
        }

        var slots = dark ? _darkSlots : _lightSlots;
        return slot >= 1 && slot <= slots.Length ? slots[slot - 1] : C((dark ? _dark : _light).Muted);
    }

    /// <summary>
    /// The chart slots of these settings: the longer palette's count in both themes; past it "Other" in gray, or with a generator mode as many as
    /// charts ask for (<see cref="MadeAtOnce"/> made now; the categories, levels and token series take slots 1 to 7 by key).
    /// </summary>
    private static void MakeSlots(Settings s)
    {
        _applied = null;
        _lightKeys = _darkKeys = null;
        var count = Math.Max(ChartPalette(false, s.Light).Length, ChartPalette(true, s.Dark).Length);
        var generates = PaletteGenerator.Generates(s.ChartColors);
        W.ChartSlots = generates ? int.MaxValue : count;
        var made = generates ? Math.Max(count, MadeAtOnce) : count;
        _lightSlots = Padded(false, Slots(false, s, made), made);
        _darkSlots = Padded(true, Slots(true, s, made), made);
        _applied = s;
    }
}
