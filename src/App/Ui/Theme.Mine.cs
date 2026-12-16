// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using Avalonia.Media;
using Avalonia.Themes.Fluent;

namespace AiStackprint.Ui;

/// <summary>A theme's palette with the user's own colors in it, and Fluent's palette made from it.</summary>
internal static partial class Theme
{
    /// <summary>
    /// A theme's palette with the user's own card, area, text, muted, border and link colors in place of its own (those that read as colors);
    /// everything worked out from them (hover, inputs, switches, Fluent's) follows.
    /// </summary>
    private static Palette Mine(bool dark, ThemeColors o)
    {
        var p = dark ? _dark : _light;
        static string Or(string? mine, string theirs) => ParseHex(mine) is { } c ? c.ToString() : theirs;
        return p with
        {
            Bg = Or(o.Card, p.Bg),
            Surface = Or(o.Card, p.Surface),
            Main = Or(o.Main, p.Main),
            Side = Or(o.Side, p.Side),
            Top = Or(o.Top, p.Top),
            Fg = Or(o.Text, p.Fg),
            Muted = Or(o.Muted, p.Muted),
            Border = ParseHex(o.Border) is { } b ? b.ToString() : p.Border
        };
    }

    /// <summary>A theme's own card, main, side, top, text, muted, border and link colors (the defaults Appearance › Colors shows).</summary>
    public static (Color Card, Color Main, Color Side, Color Top, Color Text, Color Muted, Color Border, Color Link) Base(bool dark)
    {
        var p = dark ? _dark : _light;
        return (C(p.Bg), C(p.Main), C(p.Side), C(p.Top), C(p.Fg), C(p.Muted), p.Border == null ? A(C(p.Fg), p.DividerAlpha) : C(p.Border), C(p.Link));
    }

    private static ColorPaletteResources FluentPalette(Palette p)
    {
        var f = new ColorPaletteResources { Accent = C(p.Primary), ErrorText = C(p.States.DangerText) };
        Fill(f, p);
        return f;
    }

    /// <summary>Fluent's own surfaces and text from a palette (the user's card and text colors too), so built-in controls match.</summary>
    private static void Fill(ColorPaletteResources f, Palette p)
    {
        Color bg = C(p.Bg), fg = C(p.Fg);
        f.RegionColor = bg;
        f.AltHigh = bg;
        f.AltMediumHigh = A(bg, .8);
        f.AltMedium = A(bg, .6);
        f.AltMediumLow = A(bg, .4);
        f.AltLow = A(bg, .2);
        f.BaseHigh = fg;
        f.BaseMediumHigh = A(fg, .8);
        f.BaseMedium = A(fg, .6);
        f.BaseMediumLow = A(fg, .4);
        f.BaseLow = A(fg, .2);
        f.ChromeMedium = C(p.Surface);
        f.ChromeLow = C(p.Surface);
        f.ChromeAltLow = fg;
    }
}
