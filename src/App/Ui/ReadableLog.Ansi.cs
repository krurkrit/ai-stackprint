// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Text.RegularExpressions;
using AiStackprint.Services;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Media;
using Avalonia.Media.Immutable;
using Avalonia.Styling;
using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

internal partial class ReadableLog
{
    /// <summary>Shell output with its colors. Palette follows the theme at the time the step is opened.</summary>
    private static SelectableTextBlock AnsiText(List<TextDecode.AnsiRun> runs)
    {
        var tb = new SelectableTextBlock
        {
            FontFamily = Theme.Mono,
            FontSize = Theme.MonoSize,
            TextWrapping = TextWrapping.Wrap
        }.Themed(TextBlock.ForegroundProperty, Text);
        var dark = Application.Current?.ActualThemeVariant == ThemeVariant.Dark;
        tb.Inlines ??= [];
        foreach (var r in runs)
        {
            var run = new Run(r.Text);
            if (r.Color is { } c)
            {
                run.Foreground = new ImmutableSolidColorBrush(AnsiColor(c, dark));
            }

            if (r.Bold)
            {
                run.FontWeight = FontWeight.Bold;
            }

            tb.Inlines.Add(run);
        }
        return tb;
    }

    private static Color AnsiColor(int c, bool dark) =>
        c >= 0x1000000 ? Color.FromRgb((byte)(c >> 16), (byte)(c >> 8), (byte)c) : AnsiPalettes.Color(c, dark);   // the set Appearance › Colors picked for this theme

    /// <summary>Builds the expander's content the first time it opens, so hundreds of steps stay fast.</summary>
    private static Expander Lazy(Expander x, Func<Control> content)
    {
        x.PropertyChanged += (_, e) => { if (e.Property == Expander.IsExpandedProperty && x.IsExpanded && x.Content == null) { x.Content = content(); } };
        return x;
    }

    private static string FirstLine(string s)
    {
        var l = s.TrimStart().Split('\n')[0];
        return l.Length > 120 ? l[..120] + "…" : l;
    }

    [GeneratedRegex(@"```([\w+#.-]*)[^\n]*\n(.*?)```", RegexOptions.Singleline)]
    private static partial Regex FenceBlock();
}
