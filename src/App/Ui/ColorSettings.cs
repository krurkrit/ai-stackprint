// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>Appearance › Colors: card, areas, text, border, link, accent, hover, selection and levels for Light and Dark, each column in its own theme. Hex box + swatches, reset, contrast hint.</summary>
internal static partial class ColorSettings
{
    private const double SwatchesWidth = 240;   // eight swatches per row
    public static Control Build(Settings st, Action<Action> change)
    {
        var g = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions($"{Widths.Label},*,*"),
            RowSpacing = Space.L,
            ColumnSpacing = Space.XL
        };
        g.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
        g.Children.Add(ThemeColumns.Scope(false, Txt("Light theme", TextSize.Small, true)).With(t => Grid.SetColumn(t, 1)));
        g.Children.Add(ThemeColumns.Scope(true, Txt("Dark theme", TextSize.Small, true)).With(t => Grid.SetColumn(t, 2)));
        var rows = new (string Label, Func<ThemeColors, string?> Get, Action<ThemeColors, string?> Set, int Which)[]
        {
            ("Card", c => c.Card, (c, v) => c.Card = v, Card),
            ("Main area", c => c.Main, (c, v) => c.Main = v, Card + 1),
            ("Side menu", c => c.Side, (c, v) => c.Side = v, Card + 2),
            ("Top bar", c => c.Top, (c, v) => c.Top = v, Card + 3),
            ("Text", c => c.Text, (c, v) => c.Text = v, TextColor),
            ("Muted text", c => c.Muted, (c, v) => c.Muted = v, TextColor + 1),
            ("Border", c => c.Border, (c, v) => c.Border = v, TextColor + 2),
            ("Link", c => c.Link, (c, v) => c.Link = v, TextColor + 3),
            ("Accent", c => c.Accent, (c, v) => c.Accent = v, 0),
            ("Hover", c => c.Hover, (c, v) => c.Hover = v, 1),
            ("Selection", c => c.Selection, (c, v) => c.Selection = v, 2),
        };
        foreach (var r in rows)
        {
            g.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            var row = g.RowDefinitions.Count - 1;
            var label = Txt(r.Label, TextSize.Body, false, Muted).With(t => t.VerticalAlignment = VerticalAlignment.Center);   // what each is for: Help(), behind the ⓘ
            Grid.SetRow(label, row);
            g.Children.Add(label);
            for (var t = 0; t < 2; t++)
            {
                var dark = t == 1;
                var colors = dark ? st.Dark : st.Light;
                var cell = ThemeColumns.Scope(dark, Editor(r.Get(colors), Default(dark, r.Which), dark, r.Which, v => change(() => r.Set(colors, v))));
                Grid.SetRow(cell, row);
                Grid.SetColumn(cell, t + 1);
                g.Children.Add(cell);
            }
        }

        ThemeColumns.Backdrops(g);
        return g;
    }

    /// <summary>What each color is for, and how to set one (the ⓘ beside the Colors title).</summary>
    public static Control Help() => HeaderHelp.Panel("Colors",
    [
        ("Card", "Cards, lists, panels and text boxes; each column here shows its theme's card."),
        ("Main area, side menu, top bar", "The page behind the cards, the menu on the left and the bar at the top."),
        ("Text, muted text", "Body text, and labels and notes. Keep 7.1:1 on the card: a note shows below that."),
        ("Border", "Dividers and the borders of text boxes and drop-downs."),
        ("Link", "Links; empty follows the accent."),
        ("Accent", "Buttons, links and the selected menu item."),
        ("Hover", "Rows and buttons under the pointer."),
        ("Selection", "Selected text in logs, editors and text boxes."),
        ("Setting one", "Type #RRGGBB or click the swatch; opacity is separate. Empty or ↺ is the default.")
    ]);

    /// <summary>Row kinds past accent (0), hover (1) and selection (2): the areas from <see cref="Card"/>, the inks from <see cref="TextColor"/>.</summary>
    private const int Card = 10, TextColor = 20;

    private static Color Default(bool dark, int which)
    {
        var b = Theme.Base(dark);
        if (which >= TextColor)
        {
            return (which - TextColor) switch { 0 => b.Text, 1 => b.Muted, 2 => b.Border, _ => b.Link };
        }

        if (which >= Card)
        {
            return (which - Card) switch { 0 => b.Card, 1 => b.Main, 2 => b.Side, _ => b.Top };
        }

        var d = Theme.Defaults(dark);
        return which switch { 0 => d.Accent, 1 => d.Hover, _ => d.Selection };
    }

    private static string Rgb(Color c) => $"#{c.R:X2}{c.G:X2}{c.B:X2}";

    /// <summary><paramref name="c"/> as seen over <paramref name="under"/> (its opacity blended in).</summary>
    private static Color Opaque(Color c, Color under) => Color.FromUInt32(Services.Contrast.Blend(c.ToUInt32(), under.ToUInt32()));

    /// <summary>Contrast against what the color is used with; a hint below the 7.1:1 minimum, never a block.</summary>
    private static string? Note(Color c, bool dark, int which)
    {
        var d = Theme.Defaults(dark);
        var ratio = which switch
        {
            0 => Math.Max(ContrastRatio(Theme.AccentTexts.Light, c), ContrastRatio(Theme.AccentTexts.Dark, c)),   // button text on the accent (the app picks the better one)
            2 => ContrastRatio(d.Text, Opaque(c, d.Background)),   // text on top of the selection
            >= Card and < TextColor => ContrastRatio(d.Text, Opaque(c, d.Background)),   // the theme's text on this area
            TextColor or TextColor + 1 or TextColor + 3 => ContrastRatio(Opaque(c, d.Background), d.Background),   // this text on the theme's card
            _ => 99
        };
        return ratio >= Services.Contrast.Minimum ? null
            : which == 0 ? $"Contrast {ratio:0.0}:1 — buttons use a deeper shade of it to reach 7.1:1"   // Theme.Keys moves the button fill (Contrast.AtLeast)
            : $"Contrast {ratio:0.0}:1 — below the 7.1:1 minimum";
    }
}
