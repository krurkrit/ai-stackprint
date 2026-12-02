// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Globalization;

using AiStackprint.Services;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>
/// "When you work" on the Usage page: tokens by hour of day, one small panel per weekday (Monday first), all on one scale so a quiet day looks quiet. Each line is smooth
/// (<see cref="MonotoneCurve"/>, so it never shows a peak or a dip that was not measured); a tip over a panel gives the weekday's average day and its busiest hour.
/// </summary>
internal static class WorkHours
{
    /// <summary>The panels, one per weekday, from <paramref name="days"/> (<see cref="UsageHours.ByWeekday"/>: 7 × 24 average tokens).</summary>
    public static Control Build(double[][] days)
    {
        var max = days.Max(d => d.Max());
        var grid = new Grid { ColumnSpacing = Space.L };
        for (var w = 0; w < days.Length; w++)
        {
            grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
            var name = DayNames.Names[w];
            var total = days[w].Sum();
            var busiest = Array.IndexOf(days[w], days[w].Max());
            var tip = total > 0
                ? $"{name}: {UsageCard.Fmt((long)total)} tokens on an average day\nBusiest hour {busiest:00}:00–{busiest + 1:00}:00 ({UsageCard.Fmt((long)days[w][busiest])})"
                : $"{name}: no use";
            var panel = new StackPanel
            {
                Spacing = Space.XS,
                Background = Avalonia.Media.Brushes.Transparent,   // the tip works over the whole panel
                Children = { Txt(name, TextSize.Small, false, Muted), new HourLine(days[w], max, $"{name}: {tip.Replace('\n', ',')}") }
            };
            ToolTip.SetTip(panel, tip);
            Grid.SetColumn(panel, w);
            grid.Children.Add(panel);
        }

        return grid;
    }

    /// <summary>Weekday names, Monday first, in the user's language.</summary>
    private static class DayNames
    {
        public static readonly string[] Names = [.. Enumerable.Range(0, 7).Select(i => CultureInfo.CurrentCulture.DateTimeFormat.GetAbbreviatedDayName((DayOfWeek)((i + 1) % 7)))];
    }

    /// <summary>One weekday's 24 hours as a smooth line over a baseline, with 0, 12 and 24 under it.</summary>
    private sealed class HourLine : Control
    {
        private const double PlotHeight = 56, LabelGap = 4, LabelHeight = 14, Pad = 2;
        private const int Hours = 24, Noon = 12;

        private readonly double[] _v;
        private readonly double _max;

        public HourLine(double[] hours, double max, string name)
        {
            _v = hours;
            _max = max;
            ActualThemeVariantChanged += (_, _) => InvalidateVisual();
            Avalonia.Automation.AutomationProperties.SetName(this, name);
        }

        protected override Size MeasureOverride(Size availableSize) =>
            new(double.IsInfinity(availableSize.Width) ? Widths.Legend : availableSize.Width, PlotHeight + LabelGap + LabelHeight);

        private IBrush Brush(string key) => this.TryFindResource(key, ActualThemeVariant, out var b) && b is IBrush brush ? brush : Brushes.Gray;

        public override void Render(DrawingContext context)
        {
            var w = Bounds.Width;
            if (w <= 0)
            {
                return;
            }

            var bottom = PlotHeight;
            context.DrawLine(new Pen(Brush(BorderKey), Stroke.Thin), new Point(0, bottom), new Point(w, bottom));
            foreach (var h in new[] { 0, Noon, Hours })
            {
                var t = new FormattedText(h.ToString(CultureInfo.CurrentCulture), CultureInfo.CurrentCulture, FlowDirection.LeftToRight, new Typeface(Ui.Theme.Font, FontStyle.Normal, Body), Size(TextSize.Tiny), Brush(Muted));
                var x = Math.Clamp((w * h / Hours) - (t.Width / 2), 0, w - t.Width);
                context.DrawText(t, new Point(x, bottom + LabelGap));
            }

            if (_max <= 0)
            {
                return;
            }

            // The hour's value at the middle of its hour; the line starts and ends at the plot's edges
            var pts = new List<(double X, double Y)>();
            for (var h = 0; h < Hours; h++)
            {
                pts.Add(((w * (h + 0.5) / Hours), bottom - (_v[h] / _max * (bottom - Pad))));
            }

            var geo = new StreamGeometry();
            using (var g = geo.Open())
            {
                g.BeginFigure(new Point(pts[0].X, pts[0].Y), false);
                foreach (var s in MonotoneCurve.Segments(pts))
                {
                    g.CubicBezierTo(new Point(s.C1X, s.C1Y), new Point(s.C2X, s.C2Y), new Point(s.X, s.Y));
                }

                g.EndFigure(false);
            }

            context.DrawGeometry(null, new Pen(Brush(ChartKey(1)), Stroke.Medium, lineCap: PenLineCap.Round, lineJoin: PenLineJoin.Round), geo);
        }
    }
}
