// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>Appearance › Colors › Code and terminal: a set of syntax colors and a set of terminal colors for each theme, picked from the ones the app ships, with a sample of each.</summary>
internal static partial class ColorSettings
{
    private static void AddChoices(Grid g, Settings st, Action<Action> change)
    {
        g.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
        g.Children.Add(Title(T.Get("colors.group.code"), TextSize.Body).With(t => Grid.SetRow(t, g.RowDefinitions.Count - 1)));
        AddChoiceRow(g, st, change, T.Get("colors.code"), dark => (dark ? CodeThemes.Dark : CodeThemes.Light).Select(c => (c.Id, c.Label)).ToList(),
            c => c.CodeTheme, (c, v) => c.CodeTheme = v, dark => CodeThemes.Find(dark, null).Id, CodeSample);
        AddChoiceRow(g, st, change, T.Get("colors.terminal"), _ => AnsiPalettes.All.Select(c => (c.Id, c.Label)).ToList(),
            c => c.TerminalColors, (c, v) => c.TerminalColors = v, _ => AnsiPalettes.All[0].Id, TerminalSample);
    }

    private static void AddChoiceRow(Grid g, Settings st, Action<Action> change, string label, Func<bool, List<(string Id, string Label)>> options,
        Func<ThemeColors, string?> get, Action<ThemeColors, string?> set, Func<bool, string> defaultId, Func<Control> sample)
    {
        g.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
        var row = g.RowDefinitions.Count - 1;
        g.Children.Add(Txt(label, TextSize.Body, false, Muted).With(t =>
        {
            t.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetRow(t, row);
        }));
        for (var i = 0; i < 2; i++)
        {
            var dark = i == 1;
            var colors = dark ? st.Dark : st.Light;
            var items = options(dark);
            var current = items.FirstOrDefault(o => o.Id == get(colors)).Label ?? items.First(o => o.Id == defaultId(dark)).Label;
            var combo = AppearanceSection.Combo(items.Select(o => o.Label).ToList(), current, pick =>
                change(() => set(colors, items.First(o => o.Label == pick).Id is var id && id == defaultId(dark) ? null : id)));
            var cell = ThemeColumns.Scope(dark, combo);
            Grid.SetRow(cell, row);
            Grid.SetColumn(cell, i + 1);
            g.Children.Add(cell);
        }

        var preview = sample().With(c =>
        {
            Grid.SetRow(c, row);
            Grid.SetColumn(c, 3);
            c.VerticalAlignment = VerticalAlignment.Center;
        });
        g.Children.Add(preview);
    }

    /// <summary>A line of code in the colors set for the theme the app is in.</summary>
    private static Control CodeSample() => new CodeView(".js", true, false, true) { Text = "const name = \"skill\";", Width = Widths.Field, HorizontalAlignment = HorizontalAlignment.Left };

    /// <summary>Terminal output in the colors set for the theme the app is in: error (red), ok (green), warn (yellow), then plain.</summary>
    private static Control TerminalSample()
    {
        var dark = Application.Current?.ActualThemeVariant == ThemeVariant.Dark;
        var tb = Txt("").With(t =>
        {
            t.FontFamily = Theme.Mono;
            t.FontSize = Theme.MonoSize;
            t.Inlines ??= [];
        });
        foreach (var (text, color) in new[] { ("error ", 1), ("ok ", 2), ("warn ", 3), ("exit 0", -1) })
        {
            var run = new Run(text);
            if (color >= 0)
            {
                run.Foreground = new SolidColorBrush(AnsiPalettes.Color(color, dark));
            }

            tb.Inlines!.Add(run);
        }

        return tb;
    }
}
