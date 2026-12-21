// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>
/// Appearance › Colors: surfaces, text and lines, controls, status, highlights and diff lines for Light and Dark, each column in its own theme, then a preview of each
/// as saved. Hex box + swatches, reset, contrast hint.
/// </summary>
internal static partial class ColorSettings
{
    private const double SwatchesWidth = 240;   // eight swatches per row

    /// <summary>One row: its kind (<see cref="Default"/>), how it reads and writes a theme's value, and whether it has an opacity box.</summary>
    private sealed record Row(string Label, int Which, Func<ThemeColors, string?> Get, Action<ThemeColors, string?> Set, bool Opacity = true);

    /// <summary>The groups, in page order.</summary>
    private static readonly (string Group, Row[] Rows)[] _groups =
    [
        ("Surfaces",
        [
            new("Card", Card, c => c.Card, (c, v) => c.Card = v),
            new("Main area", Card + 1, c => c.Main, (c, v) => c.Main = v),
            new("Side menu", Card + 2, c => c.Side, (c, v) => c.Side = v),
            new("Top bar", Card + 3, c => c.Top, (c, v) => c.Top = v),
        ]),
        ("Text and lines",
        [
            new("Text", TextColor, c => c.Text, (c, v) => c.Text = v),
            new("Muted text", TextColor + 1, c => c.Muted, (c, v) => c.Muted = v),
            new("Border", TextColor + 2, c => c.Border, (c, v) => c.Border = v),
            new("Link", TextColor + 3, c => c.Link, (c, v) => c.Link = v),
        ]),
        ("Controls",
        [
            new("Accent", 0, c => c.Accent, (c, v) => c.Accent = v),
            new("Hover", 1, c => c.Hover, (c, v) => c.Hover = v),
            new("Selection", 2, c => c.Selection, (c, v) => c.Selection = v),
        ]),
        ("Status",
        [
            new("Success text", Status, c => c.SuccessText, (c, v) => c.SuccessText = v, false),
            new("Warning text", Status + 1, c => c.WarningText, (c, v) => c.WarningText = v, false),
            new("Error text", Status + 2, c => c.ErrorText, (c, v) => c.ErrorText = v, false),
            new("Success mark", Status + 3, c => c.SuccessMark, (c, v) => c.SuccessMark = v, false),
            new("Warning mark", Status + 4, c => c.WarningMark, (c, v) => c.WarningMark = v, false),
            new("Error mark", Status + 5, c => c.ErrorMark, (c, v) => c.ErrorMark = v, false),
            new("Danger button", Status + 6, c => c.Danger, (c, v) => c.Danger = v, false),
        ]),
        ("Highlights",
        [
            new("New log lines", Lines, c => c.NewLine, (c, v) => c.NewLine = v),
            new("New lines ring", Lines + 1, c => c.NewLineRing, (c, v) => c.NewLineRing = v, false),
            new("Changed lines", Lines + 2, c => c.Changed, (c, v) => c.Changed = v),
            new("Added lines", Lines + 3, c => c.Added, (c, v) => c.Added = v),
            new("Removed lines", Lines + 4, c => c.Removed, (c, v) => c.Removed = v),
        ]),
    ];

    public static Control Build(Settings st, Action<Action> change)
    {
        var g = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions($"{Widths.Label},*,*,*"),
            RowSpacing = Space.L,
            ColumnSpacing = Space.XL
        };
        g.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
        g.Children.Add(ThemeColumns.Scope(false, Txt("Light theme", TextSize.Badge, true)).With(t => Grid.SetColumn(t, 1)));
        g.Children.Add(ThemeColumns.Scope(true, Txt("Dark theme", TextSize.Badge, true)).With(t => Grid.SetColumn(t, 2)));
        g.Children.Add(Txt("Preview", TextSize.Description, false, Muted).With(t => Grid.SetColumn(t, 3)));
        foreach (var (group, rows) in _groups)
        {
            g.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            g.Children.Add(Title(group, TextSize.Body).With(t => Grid.SetRow(t, g.RowDefinitions.Count - 1)));
            foreach (var r in rows)
            {
                AddRow(g, st, change, r);
            }
        }

        AddChoices(g, st, change);
        ThemeColumns.Backdrops(g);
        return g;
    }

    private static void AddRow(Grid g, Settings st, Action<Action> change, Row r)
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
            var cell = ThemeColumns.Scope(dark, Editor(r.Get(colors), Default(dark, r.Which), dark, r.Which, v => change(() => r.Set(colors, v)), r.Opacity));
            Grid.SetRow(cell, row);
            Grid.SetColumn(cell, t + 1);
            g.Children.Add(cell);
        }

        var sample = Sample(r.Which).With(c =>
        {
            Grid.SetRow(c, row);
            Grid.SetColumn(c, 3);
        });
        g.Children.Add(sample);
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
        ("Status", "Text for Installed, warnings and errors (7.1:1 on the card), and the marks beside them: icons, dots and bars (3:1)."),
        ("Danger button", "Remove, Delete and Clear; its hover and pressed shades are made from it."),
        ("Highlights", "New log lines, steps and search results while they fade (the fill, and the ring around it), and changed, added and removed lines in a diff."),
        ("Code and terminal", "The syntax colors of code, logs and configs, and the colors of terminal output in logs: a set for each theme, from the ones the app ships."),
        ("Setting one", "Type #RRGGBB or click the swatch; opacity is separate. Empty or ↺ is the default; the preview shows what is saved.")
    ]);

    /// <summary>Row kinds past accent (0), hover (1) and selection (2): the areas from <see cref="Card"/>, the inks from <see cref="TextColor"/>, status from <see cref="Status"/>, highlights from <see cref="Lines"/>.</summary>
    private const int Card = 10, TextColor = 20, Status = 30, Lines = 40;

    private static Color Default(bool dark, int which)
    {
        if (which >= Lines)
        {
            var h = Theme.Statuses(dark);
            return (which - Lines) switch { 0 => h.NewLine, 1 => h.NewLineRing, 2 => h.Changed, 3 => h.Added, _ => h.Removed };
        }

        if (which >= Status)
        {
            var s = Theme.Statuses(dark);
            return (which - Status) switch { 0 => s.SuccessText, 1 => s.WarningText, 2 => s.ErrorText, 3 => s.SuccessMark, 4 => s.WarningMark, 5 => s.ErrorMark, _ => s.Danger };
        }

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

    private const double MarkMinimum = 3;   // icons, dots and bars (WCAG non-text contrast)

    /// <summary>Contrast against what the color is used with; a hint below the minimum (7.1:1, a mark 3:1), never a block.</summary>
    private static string? Note(Color c, bool dark, int which)
    {
        var d = Theme.Defaults(dark);
        var minimum = which is >= Status + 3 and < Status + 6 ? MarkMinimum : Services.Contrast.Minimum;
        var ratio = which switch
        {
            0 => Math.Max(ContrastRatio(Theme.AccentTexts.Light, c), ContrastRatio(Theme.AccentTexts.Dark, c)),   // button text on the accent (the app picks the better one)
            2 or Lines or >= Lines + 2 => ContrastRatio(d.Text, Opaque(c, d.Background)),   // text on top of the selection, a new log line, a changed, added or removed line
            >= Card and < TextColor => ContrastRatio(d.Text, Opaque(c, d.Background)),   // the theme's text on this area
            TextColor or TextColor + 1 or TextColor + 3 or (>= Status and < Status + 6) => ContrastRatio(Opaque(c, d.Background), d.Background),   // this text, or this mark, on the theme's card
            Status + 6 => Math.Max(ContrastRatio(Colors.White, c), ContrastRatio(Theme.AccentTexts.Dark, c)),   // button text on the danger fill (the app picks the better one)
            _ => 99   // a border, the ring: no minimum
        };
        return ratio >= minimum ? null
            : which == 0 ? $"Contrast {ratio:0.0}:1 — buttons use a deeper shade of it to reach 7.1:1"   // Theme.Keys moves the button fill (Contrast.AtLeast)
            : $"Contrast {ratio:0.0}:1 — below the {minimum:0.#}:1 minimum";
    }
}
