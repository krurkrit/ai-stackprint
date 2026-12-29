// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>The tokens of each of the last seven days, each beside the same weekday of the week before when there is one to compare with.</summary>
internal static class WeekBars
{
    private const double BarHeight = 84;

    public static Control Build(WeekReport week)
    {
        var before = week.Before?.PerDay;
        var top = Math.Max(1, Math.Max(week.Now.PerDay.Max(), before?.Max() ?? 0));
        var grid = new Grid { ColumnSpacing = Space.S };
        var bars = new List<Control>();
        var first = WeekReport.First(week.Today);
        for (var i = 0; i < WeekReport.Days; i++)
        {
            var day = first.AddDays(i);
            var pair = new Grid { ColumnDefinitions = new ColumnDefinitions(before == null ? "*" : "*,*"), ColumnSpacing = Space.XXS, Height = BarHeight };
            foreach (var (tokens, key, side) in new[] { (before?[i] ?? 0, ChartKey(2), 0), (week.Now.PerDay[i], ChartKey(1), before == null ? 0 : 1) })
            {
                if (tokens > 0)
                {
                    var bar = new Border { Height = Math.Max(1, BarHeight * tokens / top), VerticalAlignment = VerticalAlignment.Bottom, CornerRadius = new CornerRadius(Space.XXS, Space.XXS, 0, 0) }.Themed(Border.BackgroundProperty, key);
                    Grid.SetColumn(bar, side);
                    pair.Children.Add(bar);
                    bars.Add(bar);
                }
            }

            var name = Txt(T.Date(day.ToDateTime(TimeOnly.MinValue), "date.weekdayOnly"), day == week.Today ? TextSize.Badge : TextSize.Description, day == week.Today, day == week.Today ? W.Text : Muted).With(t => t.HorizontalAlignment = HorizontalAlignment.Center);
            var line = new Border { Height = Stroke.Thin, Margin = new Thickness(-Space.XS, 0) }.Themed(Border.BackgroundProperty, BorderKey);   // into the gap on both sides, so the days share one line
            var both = new StackPanel { Background = Avalonia.Media.Brushes.Transparent, Children = { pair, line, name.With(t => t.Margin = new Thickness(0, Space.XS, 0, 0)) } };
            ToolTip.SetTip(both, $"{Day(day)}: {Tokens(week.Now.PerDay[i])}" + (before == null ? "" : $"\n{Day(day.AddDays(-WeekReport.Days))}: {Tokens(before[i])}"));
            grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
            Grid.SetColumn(both, i);
            grid.Children.Add(both);
        }

        Motion.Grow(bars, grid, $"week:{string.Join(',', week.Now.PerDay)}:{string.Join(',', before ?? [])}", up: true);
        return grid;
    }

    public static Control Legend() => Row(DotText(T.Get("numbers.last7"), ChartKey(1)), DotText(T.Get("week.before"), ChartKey(2)));

    private static string Day(DateOnly day) => T.Date(day.ToDateTime(TimeOnly.MinValue), "date.weekday");

    private static string Tokens(long n) => T.Get("common.tokens", ("tokens", UsageCard.Fmt(n)));
}
