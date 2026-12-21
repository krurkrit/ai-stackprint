// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Globalization;

using AiStackprint.Services;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>
/// Per-day stacked bars (the daily chart of the Usage card and the Usage page): one column per day, parts stacked bottom up in the order of <c>keys</c>,
/// a tooltip over the whole column, and a value axis at the left with four even steps up to the largest day rounded up (<see cref="AxisScale"/>).
/// </summary>
internal static class DayBars
{
    private const double ColumnWidth = 28;   // widest column
    private const double LabelWidth = 2 * ColumnWidth;   // a day label: wider than a narrow column, centered on it and overhanging into the unlabeled ones beside it

    /// <summary>Over a day only the archive has.</summary>
    internal const string KeptTip = "Kept by AI Stackprint: counts only, no prompts";

    /// <summary>Under a chart that shows such days.</summary>
    internal const string KeptNote = "A dot under a day means AI Stackprint kept it: the tool no longer has its logs of that day, so only the counts remain (no prompts or file names).";
    private const double LabelRow = 16;   // the day label's row, the same in every column so the kept-day dots line up

    /// <param name="bars">One entry per day, in order: the parts (same order and count as <paramref name="keys"/>) and the tooltip text.</param>
    /// <param name="keys">Theme color key of each part.</param>
    /// <param name="money">The values are cost: the axis labels start with "$" and may have cents; otherwise they are token counts.</param>
    /// <param name="archived">Days drawn faded: they come from the usage archive, not from the logs.</param>
    /// <param name="percent">The values are percents: the axis runs 0 %, 50 %, 100 % whatever the largest day.</param>
    public static Control Build(List<(DateOnly Day, double[] Parts, string Tip)> bars, string[] keys, bool money = false, IReadOnlySet<DateOnly>? archived = null, bool percent = false)
    {
        const double barHeight = 140;
        var axis = percent ? AxisScale.For(100, sections: 2) : AxisScale.For(bars.Max(v => v.Parts.Sum()), whole: !money);
        var max = axis.Top;
        var grid = new Grid
        {
            ColumnSpacing = Space.XS,
            Height = barHeight + 22,
            Margin = new Thickness(0, Space.S, 0, 0)
        };
        // A label every few days (every day in a week), counted from the 1st of a month when one is shown so the month's name always gets its label
        var step = Math.Max(1, (int)Math.Ceiling(bars.Count / 8.0));
        var anchor = Math.Max(0, bars.FindIndex(b => b.Day.Day == 1));
        for (var i = 0; i < bars.Count; i++)
        {
            grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
            var col = new Grid
            {
                RowDefinitions = new RowDefinitions($"{barHeight},{LabelRow},Auto"),
                Background = Avalonia.Media.Brushes.Transparent
            };   // transparent: the tooltip works over the whole column
            var stack = new StackPanel
            {
                VerticalAlignment = VerticalAlignment.Bottom,
                MaxWidth = ColumnWidth
            };
            for (var j = bars[i].Parts.Length - 1; j >= 0; j--)
            {
                if (bars[i].Parts[j] > 0)
                {
                    stack.Children.Add(new Border { Height = Math.Max(1, barHeight * bars[i].Parts[j] / max) }.Themed(Border.BackgroundProperty, keys[j]));
                }
            }

            col.Children.Add(stack);   // first: Motion.Grow below takes it as the bar
            if ((i - anchor) % step == 0)
            {
                // Like the pace chart: the day of the month, the month's short name on its 1st, and a tick across the 0 line
                var day = bars[i].Day;
                var label = Txt(day.Day == 1 ? day.ToString("MMM", CultureInfo.CurrentCulture) : day.Day.ToString(CultureInfo.CurrentCulture), TextSize.ChartLabel, false, Muted).With(t =>
                {
                    t.TextWrapping = Avalonia.Media.TextWrapping.NoWrap;
                    t.Width = LabelWidth;
                    t.TextAlignment = Avalonia.Media.TextAlignment.Center;
                    t.HorizontalAlignment = HorizontalAlignment.Center;
                    t.Margin = new Thickness(0, Space.XS, 0, 0);
                });
                Grid.SetRow(label, 1);
                var tick = new Border
                {
                    Width = Stroke.Thin,
                    Height = Space.M,
                    VerticalAlignment = VerticalAlignment.Bottom,
                    Margin = new Thickness(0, 0, 0, -Space.XS),
                    ZIndex = -1   // behind the bar: only the part below the 0 line shows under a day with use
                }.Themed(Border.BackgroundProperty, Muted);
                col.Children.Add(tick);
                col.Children.Add(label);
            }

            if (archived?.Contains(bars[i].Day) == true)
            {
                var dot = new Border { Width = Space.XS, Height = Space.XS, CornerRadius = new CornerRadius(Space.XS), HorizontalAlignment = HorizontalAlignment.Center }.Themed(Border.BackgroundProperty, Muted);
                Grid.SetRow(dot, 2);
                col.Children.Add(dot);
            }

            ToolTip.SetTip(col, bars[i].Tip);
            Grid.SetColumn(col, i);
            grid.Children.Add(col);
        }
        // the columns grow up the first time these numbers show; the day labels stay still
        Motion.Grow([.. grid.Children.OfType<Grid>().Select(c => c.Children[0])], grid, "days:" + string.Join(",", keys) + ":" + string.Join(",", bars.Select(b => $"{b.Day}={string.Join("+", b.Parts)}")), up: true);
        return WithAxis(grid, axis, barHeight, money ? "$" : "", percent ? "%" : "");
    }

    /// <summary>
    /// The value labels at the left and a grid line at each step behind the bars. Each label sits in a row one step tall, centered on its line:
    /// the rows run half a step above the top line and below the bottom one, so the bars start half a step down.
    /// </summary>
    private static Grid WithAxis(Grid bars, AxisScale axis, double barHeight, string prefix, string suffix)
    {
        var step = barHeight / axis.Sections;
        var top = (step / 2) + bars.Margin.Top;   // the top line: half a label row down
        var labels = new Grid { Margin = new Thickness(0, bars.Margin.Top, Space.S, 0) };
        var lines = new Grid
        {
            Height = barHeight,
            VerticalAlignment = VerticalAlignment.Top,
            Margin = new Thickness(0, top, 0, 0)
        };
        for (var i = axis.Sections; i >= 0; i--)
        {
            labels.RowDefinitions.Add(new RowDefinition(step, GridUnitType.Pixel));
            var label = Txt(axis.Label(i, prefix) + suffix, TextSize.ChartLabel, false, Muted).With(t =>
            {
                t.HorizontalAlignment = HorizontalAlignment.Right;
                t.VerticalAlignment = VerticalAlignment.Center;
            });
            Grid.SetRow(label, labels.Children.Count);
            labels.Children.Add(label);
            if (i > 0)
            {
                lines.RowDefinitions.Add(new RowDefinition(GridLength.Star));
                var bottom = i == 1 ? Stroke.Thin : 0;   // the last row also draws the 0 line
                var line = new Border { BorderThickness = new Thickness(0, Stroke.Thin, 0, bottom) }.Themed(Border.BorderBrushProperty, BorderKey);
                Grid.SetRow(line, lines.Children.Count);
                lines.Children.Add(line);
            }
        }

        bars.Margin = new Thickness(0, top, 0, 0);
        bars.VerticalAlignment = VerticalAlignment.Top;   // with few steps the labels are taller than the bars: centered, they would sit below the lines
        var plot = new Grid { Children = { lines, bars } };
        var chart = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*") };
        Grid.SetColumn(plot, 1);
        chart.Children.Add(labels);
        chart.Children.Add(plot);
        return chart;
    }
}
