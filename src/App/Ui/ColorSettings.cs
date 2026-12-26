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
/// as saved. Hex box + swatches, reset.
/// </summary>
internal static partial class ColorSettings
{
    private const double SwatchesWidth = 240;   // eight swatches per row

    /// <summary>One row: its kind (<see cref="Default"/>), how it reads and writes a theme's value, and whether it has an opacity box.</summary>
    private sealed record Row(string LabelId, int Which, Func<ThemeColors, string?> Get, Action<ThemeColors, string?> Set, bool Opacity = true);

    /// <summary>The groups, in page order.</summary>
    private static readonly (string GroupId, Row[] Rows)[] _groups =
    [
        ("colors.group.surfaces",
        [
            new("colors.card", Card, c => c.Card, (c, v) => c.Card = v),
            new("colors.mainArea", Card + 1, c => c.Main, (c, v) => c.Main = v),
            new("colors.sideMenu", Card + 2, c => c.Side, (c, v) => c.Side = v),
            new("colors.topBar", Card + 3, c => c.Top, (c, v) => c.Top = v),
        ]),
        ("colors.group.textAndLines",
        [
            new("colors.text", TextColor, c => c.Text, (c, v) => c.Text = v),
            new("colors.mutedText", TextColor + 1, c => c.Muted, (c, v) => c.Muted = v),
            new("colors.border", TextColor + 2, c => c.Border, (c, v) => c.Border = v),
            new("colors.link", TextColor + 3, c => c.Link, (c, v) => c.Link = v),
        ]),
        ("colors.group.controls",
        [
            new("colors.accent", 0, c => c.Accent, (c, v) => c.Accent = v),
            new("colors.hover", 1, c => c.Hover, (c, v) => c.Hover = v),
            new("colors.selection", 2, c => c.Selection, (c, v) => c.Selection = v),
        ]),
        ("colors.group.status",
        [
            new("colors.successText", Status, c => c.SuccessText, (c, v) => c.SuccessText = v, false),
            new("colors.warningText", Status + 1, c => c.WarningText, (c, v) => c.WarningText = v, false),
            new("colors.errorText", Status + 2, c => c.ErrorText, (c, v) => c.ErrorText = v, false),
            new("colors.successMark", Status + 3, c => c.SuccessMark, (c, v) => c.SuccessMark = v, false),
            new("colors.warningMark", Status + 4, c => c.WarningMark, (c, v) => c.WarningMark = v, false),
            new("colors.errorMark", Status + 5, c => c.ErrorMark, (c, v) => c.ErrorMark = v, false),
            new("colors.dangerButton", Status + 6, c => c.Danger, (c, v) => c.Danger = v, false),
        ]),
        ("colors.group.highlights",
        [
            new("colors.newLogLines", Lines, c => c.NewLine, (c, v) => c.NewLine = v),
            new("colors.newLinesRing", Lines + 1, c => c.NewLineRing, (c, v) => c.NewLineRing = v, false),
            new("colors.changedLines", Lines + 2, c => c.Changed, (c, v) => c.Changed = v),
            new("colors.addedLines", Lines + 3, c => c.Added, (c, v) => c.Added = v),
            new("colors.removedLines", Lines + 4, c => c.Removed, (c, v) => c.Removed = v),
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
        g.Children.Add(ThemeColumns.Scope(false, Txt(T.Get("appearance.light"), TextSize.Badge, true)).With(t => Grid.SetColumn(t, 1)));
        g.Children.Add(ThemeColumns.Scope(true, Txt(T.Get("appearance.dark"), TextSize.Badge, true)).With(t => Grid.SetColumn(t, 2)));
        g.Children.Add(Txt(T.Get("appearance.preview"), TextSize.Description, false, Muted).With(t => Grid.SetColumn(t, 3)));
        foreach (var (group, rows) in _groups)
        {
            g.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            g.Children.Add(Title(T.Get(group), TextSize.Body).With(t => Grid.SetRow(t, g.RowDefinitions.Count - 1)));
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
        var label = Txt(T.Get(r.LabelId), TextSize.Body, false, Muted).With(t => t.VerticalAlignment = VerticalAlignment.Center);   // what each is for: Help(), behind the ⓘ
        Grid.SetRow(label, row);
        g.Children.Add(label);
        for (var t = 0; t < 2; t++)
        {
            var dark = t == 1;
            var colors = dark ? st.Dark : st.Light;
            var cell = ThemeColumns.Scope(dark, Editor(r.Get(colors), Default(dark, r.Which), v => change(() => r.Set(colors, v)), r.Opacity));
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
    public static Control Help() => HeaderHelp.Panel(T.Get("appearance.colors"),
    [
        (T.Get("colors.help.card"), T.Get("colors.help.card.text")),
        (T.Get("colors.help.mainAreaSideMenuTopBar"), T.Get("colors.help.mainAreaSideMenuTopBar.text")),
        (T.Get("colors.help.textMutedText"), T.Get("colors.help.textMutedText.text")),
        (T.Get("colors.help.border"), T.Get("colors.help.border.text")),
        (T.Get("colors.help.link"), T.Get("colors.help.link.text")),
        (T.Get("colors.help.accent"), T.Get("colors.help.accent.text")),
        (T.Get("colors.help.hover"), T.Get("colors.help.hover.text")),
        (T.Get("colors.help.selection"), T.Get("colors.help.selection.text")),
        (T.Get("colors.help.status"), T.Get("colors.help.status.text")),
        (T.Get("colors.help.dangerButton"), T.Get("colors.help.dangerButton.text")),
        (T.Get("colors.help.highlights"), T.Get("colors.help.highlights.text")),
        (T.Get("colors.help.codeAndTerminal"), T.Get("colors.help.codeAndTerminal.text")),
        (T.Get("colors.help.settingOne"), T.Get("colors.help.settingOne.text"))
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

}
