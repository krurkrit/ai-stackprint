// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using AiStackprint.Services;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

internal static partial class LimitsView
{
    /// <summary>Points over or under the even pace that still count as on pace.</summary>
    private const double OnPace = 5;

    /// <summary>Use left at the reset worth pointing out.</summary>
    private const double Leftover = 10;

    /// <summary>
    /// The pace of the longest window (weekly) on the app page: three cards (the weekly window against an even pace, the short 5-hour window,
    /// and where this pace ends up), a legend of the line styles, and the chart. Drawn from the readings kept in <see cref="LimitHistory"/>;
    /// null when no window has a known length and reset.
    /// </summary>
    internal static Control? Pace(Ctx x, AppDefinition d, LimitSnapshot s)
    {
        if (LimitPacing.Compute(s, x.Limits.History.Readings(d.Id), DateTime.Now) is not { } p)
        {
            return null;
        }

        var sp = new StackPanel { Spacing = Space.L, Margin = new Thickness(0, Space.M, 0, 0) };
        var cards = new List<Control>();
        var ahead = p.Used - p.PaceNow;
        cards.Add(Stat($"{p.Name} limit", $"{p.Used:0}% used",
            Math.Abs(ahead) <= OnPace ? (Mark.Good, $"On the even pace ({p.PaceNow:0}% by now)")
            : ahead > 0 ? (Mark.Warning, $"{ahead:0}% over the even pace ({p.PaceNow:0}% by now)")
            : (Mark.Info, $"{-ahead:0}% under the even pace ({p.PaceNow:0}% by now)")));
        if (p.Short is { } sh)
        {
            cards.Add(Stat($"{sh.Name} limit", $"{sh.Used:0}% used", sh.FullAt is { } f
                ? (Mark.Warning, $"Over its pace: full about {f:HH:mm}, resets {Reset(sh.End)}")
                : (Mark.Good, $"Under its pace; resets {Reset(sh.End)}")));
        }

        cards.Add(p.FullAt is { } full
            ? Stat("At this pace", $"Limit {full:ddd HH:mm}", (Mark.Warning, $"{Span(p.End - full)} before the reset. Slow to {p.PerDayToLast:0.#}% a day to last."))
            : p.LeftAtReset > Leftover
                ? Stat("At this pace", $"{p.LeftAtReset:0}% left", (Mark.Info, $"Unused at the reset ({p.End:ddd HH:mm}). You can use about {p.PerDayToLast:0.#}% a day."))
                : Stat("At this pace", "Lasts to the reset", (Mark.Good, $"About {p.LeftAtReset:0}% left at the reset ({p.End:ddd HH:mm}).")));
        var row = new Grid { ColumnSpacing = Space.L };
        foreach (var c in cards)
        {
            Grid.SetColumn(c, row.ColumnDefinitions.Count);
            row.ColumnDefinitions.Add(new ColumnDefinition(1, GridUnitType.Star));
            row.Children.Add(c);
        }

        sp.Children.Add(row);
        var view = new StackPanel { Spacing = Space.L };
        var windows = LimitPacing.Windows(s);   // biggest first: [ Weekly | 5-hour ], or more when the app has more limits
        void Show()
        {
            var pick = _shown.TryGetValue(d.Id, out var chosen) && windows.Contains(chosen) ? chosen : p.Name;
            view.Children.Clear();
            // The switch sits at the left of the legend's line
            var sw = windows.Count > 1 ? W.Segmented([.. windows.Select(w => (w, w))], pick, v =>
            {
                _shown[d.Id] = v;
                Show();
            }) : null;
            view.Children.Add(pick == p.Name ? LongChart(x, s, p, sw)
                : p.Short is { } sh && pick == sh.Name ? ShortChart(x, d, s, p, sh, sw)
                : LimitPacing.Compute(s, x.Limits.History.Readings(d.Id), DateTime.Now, pick) is { } other ? LongChart(x, s, other, sw)
                : Reset(pick, sw));
        }

        Show();
        sp.Children.Add(view);
        return sp;
    }

    /// <summary>The window each app's pace chart shows (for this run); the biggest at first.</summary>
    private static readonly Dictionary<string, string> _shown = [];

    /// <summary>The weekly view: the legend, the chart over the whole window, and where its readings come from.</summary>
    private static StackPanel LongChart(Ctx x, LimitSnapshot s, LimitPace p, Control? sw)
    {
        var sp = new StackPanel { Spacing = Space.L };
        var legend = new WrapPanel();
        Legend(legend, $"{p.Name} use", p.Name, p.Short is { Share: not null } withLine ? withLine.Name : null);
        sp.Children.Add(LegendRow(legend, sw));
        sp.Children.Add(new PaceChart(p));
        var note = $"Drawn from the readings taken while AI Stackprint is open (every {x.Limits.Interval.TotalMinutes:0} min)" + (s.FromLogs ? " and those the app wrote in its log" : "") + ".";
        if (p.Short is { Share: null } sh2)
        {
            note += $" The {sh2.Name} pace line shows once the {sh2.Name} limit has risen 10% between readings.";
        }

        sp.Children.Add(Txt(note, TextSize.Caption, false, Muted));
        return sp;
    }

    /// <summary>
    /// The 5-hour view: the same chart zoomed to the current short window, on its own scale (100 % = that window's quota), with its even pace (the
    /// 5-hour pace), the weekly even pace on that scale and the forecast; alerts come only while the use is over the 5-hour pace (<see cref="LimitAlerts"/>).
    /// </summary>
    private static Control ShortChart(Ctx x, AppDefinition d, LimitSnapshot s, LimitPace week, ShortPace sh, Control? sw)
    {
        if (LimitPacing.Compute(s, x.Limits.History.Readings(d.Id), DateTime.Now, sh.Name) is not { } z)
        {
            return Reset(sh.Name, sw);
        }

        var weekly = sh.WeeklyLine(week.Used, week.Start, week.End);
        var legend = new WrapPanel();
        Legend(legend, $"{z.Name} use", weekly != null ? week.Name : null, z.Name);
        var note = $"The current {z.Name} window, {z.Start:HH:mm} to {z.End:HH:mm}; 100% is its whole quota.";
        note += weekly != null
            ? $" A full {z.Name} window is about {sh.Share:0.#}% of the {week.Name.ToLowerInvariant()} limit: over the {week.Name.ToLowerInvariant()} pace line you use the week faster than it lasts."
            : $" The {week.Name.ToLowerInvariant()} pace line shows once the {z.Name} limit has risen 10% between readings.";
        return new StackPanel
        {
            Spacing = Space.L,
            Children = { LegendRow(legend, sw), new PaceChart(z, true, weekly, week.End), Txt(note, TextSize.Caption, false, Muted) }
        };
    }

    /// <summary>A window that has reset with no new one yet: what that means, with the switch on the same line.</summary>
    private static Control Reset(string window, Control? sw) =>
        LegendRow(Txt($"The {window} window has reset: a new one starts with your next use.", TextSize.Small, false, Muted), sw);

    private enum Mark { Good, Info, Warning }

    /// <summary>A stat card: a label, the figure, and one line with a mark that says how it stands.</summary>
    private static Border Stat(string label, string value, (Mark Mark, string Text) state)
    {
        var line = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*"), ColumnSpacing = Space.S };
        line.Children.Add((state.Mark switch
        {
            Mark.Good => new Border { Width = IconSize.S, Height = IconSize.S, Child = Dot(SuccessMark).With(m => m.HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Center) },   // as tall as an icon, so it sits on the first line
            Mark.Info => Icon("info", IconSize.S).Themed(TextElement.ForegroundProperty, Accent),
            _ => Icon("warning", IconSize.S).Themed(TextElement.ForegroundProperty, WarningMark)
        }).With(m => m.VerticalAlignment = Avalonia.Layout.VerticalAlignment.Top));
        line.Children.Add(Txt(state.Text, TextSize.Small).With(t =>
        {
            t.TextWrapping = Avalonia.Media.TextWrapping.Wrap;
            Grid.SetColumn(t, 1);
        }));
        return new Border
        {
            CornerRadius = new CornerRadius(Radius.M),
            Padding = new Thickness(Space.L),
            Child = new StackPanel
            {
                Spacing = Space.XS,
                Children = { Txt(label, TextSize.Small, false, Muted), Txt(value, TextSize.Title, true), line }
            }
        }.Themed(Border.BackgroundProperty, Subtle);
    }

    /// <summary>A legend entry: a short piece of the line as the chart draws it, then its name.</summary>
    /// <summary>The legend, the same in both views, in this order: Now, the use, the weekly pace, the 5-hour pace, Forecast; a pace without its line is left out.</summary>
    private static void Legend(WrapPanel legend, string use, string? weekly, string? five)
    {
        legend.Children.Add(NowKey(PaceChart.UseKey));
        legend.Children.Add(Key(use, PaceChart.UseKey, null));
        if (weekly != null)
        {
            legend.Children.Add(Key($"{weekly} pace", PaceChart.WeekKey, PaceChart.PaceDash, width: PaceChart.PaceWidth));
        }

        if (five != null)
        {
            legend.Children.Add(Key($"{five} pace", PaceChart.FiveKey, PaceChart.PaceDash, width: PaceChart.PaceWidth));
        }

        legend.Children.Add(Key("Forecast", PaceChart.UseKey, PaceChart.ForecastDash, round: true));
    }

    private static Control Key(string name, string key, double[]? dash, bool round = false, double width = Stroke.Medium)
    {
        var swatch = new Avalonia.Controls.Shapes.Line
        {
            StartPoint = new Point(0, Sizes.Dot / 2),
            EndPoint = new Point(Sizes.LogoS, Sizes.Dot / 2),
            Width = Sizes.LogoS,
            Height = Sizes.Dot,
            StrokeThickness = width,
            StrokeLineCap = round ? Avalonia.Media.PenLineCap.Round : Avalonia.Media.PenLineCap.Flat,
            StrokeDashArray = dash == null ? null : [.. dash],
            VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center
        }.Themed(Avalonia.Controls.Shapes.Shape.StrokeProperty, key);
        return new StackPanel
        {
            Orientation = Avalonia.Layout.Orientation.Horizontal,
            Spacing = Space.S,
            Margin = new Thickness(0, 0, Space.XL, Space.XS),
            Children = { swatch, Txt(name, TextSize.Small, false, Muted) }
        };
    }

    /// <summary>The legend entry of "Now" as the chart draws it: the faint line across the chart with your use's dot on it.</summary>
    private static Control NowKey(string key)
    {
        var mark = new Panel
        {
            Width = Sizes.LogoS,
            Height = IconSize.S,
            VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center,
            Children =
            {
                new Avalonia.Controls.Shapes.Line
                {
                    StartPoint = new Point(Sizes.LogoS / 2, 0),
                    EndPoint = new Point(Sizes.LogoS / 2, IconSize.S),
                    StrokeThickness = Stroke.Thin,
                    Opacity = PaceChart.NowOpacity
                }.Themed(Avalonia.Controls.Shapes.Shape.StrokeProperty, Muted),
                new Avalonia.Controls.Shapes.Ellipse
                {
                    Width = Sizes.Dot,
                    Height = Sizes.Dot,
                    HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Center,
                    VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center
                }.Themed(Avalonia.Controls.Shapes.Shape.FillProperty, key)
            }
        };
        return new StackPanel
        {
            Orientation = Avalonia.Layout.Orientation.Horizontal,
            Spacing = Space.S,
            Margin = new Thickness(0, 0, Space.XL, Space.XS),
            Children = { mark, Txt("Now", TextSize.Small, false, Muted) }
        };
    }

    private static string Span(TimeSpan t) => t.TotalDays >= 1 ? $"{(int)t.TotalDays} d {t.Hours} h" : t.TotalHours >= 1 ? $"{(int)t.TotalHours} h {t.Minutes} min" : $"{Math.Max(1, t.Minutes)} min";
}
