// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using AiStackprint.Services;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

internal static partial class LimitsView
{
    /// <summary>How far each app's limit resets chart is scrolled (days), for this run.</summary>
    private static readonly Dictionary<string, double> _scrolled = [];

    /// <summary>
    /// The "Limit resets" card under Plan &amp; limits: the weekly scale, longer to the right, with a line at the expiry of each unused reset
    /// (<see cref="ResetChart"/>) and what to use each day to reach the cap before it. Null when the app lists no unused reset, or its longest
    /// window is not the weekly one (a reset is paced against that window).
    /// </summary>
    internal static Control? ResetsCard(Ctx x, AppDefinition d)
    {
        var now = DateTime.Now;
        if (x.Limits.Status(d.Id).Data is not { Resets.Count: > 0 } s
            || LimitPacing.Compute(s, x.Limits.History.Readings(d.Id), now) is not { Name: "Weekly" } p)
        {
            return null;
        }

        var lines = ResetPlan.Compute(s.Resets, p.Start, p.End, p.Used, now);
        if (lines.Count == 0)
        {
            return null;
        }

        var chart = new ResetChart(p, lines);
        var bar = new ScrollBar
        {
            Orientation = Avalonia.Layout.Orientation.Horizontal,
            Minimum = 0,
            Maximum = chart.Days - chart.ViewDays,
            ViewportSize = chart.ViewDays,
            SmallChange = chart.ViewDays / 7,
            LargeChange = chart.ViewDays,
            Visibility = ScrollBarVisibility.Visible,
            AllowAutoHide = false,
            IsVisible = chart.Days > chart.ViewDays,
            Margin = new Thickness(PaceChart.Left, 0, PaceChart.Right, 0)
        };
        Avalonia.Automation.AutomationProperties.SetName(bar, T.Get("limits.resets.scroll"));
        bar.ValueChanged += (_, e) => chart.Scroll = e.NewValue;
        chart.ScrollChanged += v =>
        {
            bar.Value = v;
            _scrolled[d.Id] = v;
        };
        if (_scrolled.TryGetValue(d.Id, out var kept))
        {
            chart.Scroll = kept;   // a new reading redraws the card: it stays where you scrolled it
            bar.Value = chart.Scroll;
        }

        var legend = new WrapPanel();
        legend.Children.Add(NowKey(PaceChart.UseKey));
        legend.Children.Add(Key(T.Get("limits.legend.use", ("window", LimitNames.Window(p.Name))), PaceChart.UseKey, null));
        legend.Children.Add(Key(T.Get("limits.legend.pace", ("window", LimitNames.Window(p.Name))), PaceChart.WeekKey, PaceChart.PaceDash, width: PaceChart.PaceWidth));
        if (lines.Count > 1)
        {
            legend.Children.Add(Key(T.Get("limits.resets.pace"), PaceChart.FiveKey, PaceChart.PaceDash, width: PaceChart.PaceWidth));
        }

        legend.Children.Add(ResetKey());
        var body = new StackPanel { Spacing = Space.L };
        body.Children.Add(Txt(T.Get("limits.resets.count", ("count", lines.Count)), TextSize.Description, false, Muted));
        body.Children.Add(legend);
        body.Children.Add(new StackPanel { Children = { chart, bar } });
        for (var i = 0; i < lines.Count; i++)
        {
            body.Children.Add(Txt(Describe(lines[i], i + 1, lines.Count, now), TextSize.Description));
        }

        body.Children.Add(Txt(T.Get("limits.resets.note", ("host", LimitProviders.Find(d.Limits)!.Host)), TextSize.Description, false, Muted));
        return Section("arrow_reset", T.Get("limits.resets"), body);
    }

    /// <summary>One reset's line of text: when it expires and how fast to use the weekly limit to reach the cap before then.</summary>
    internal static string Describe(ResetLine l, int n, int of, DateTime now)
    {
        var when = T.Get("limits.resets.when", ("date", ResetChart.When(l.Reset.ExpiresAt)), ("span", LimitNames.Span(l.Reset.ExpiresAt - now)));
        var how = l.PerDay <= 0 ? T.Get("limits.resets.atCap")
            : l.InThisWindow ? T.Get("limits.resets.fromNow", ("percent", l.PerDay.ToString("0")))
            : T.Get("limits.resets.fromReset", ("percent", l.PerDay.ToString("0")), ("date", ResetChart.When(l.From)));
        return of == 1 ? T.Get("limits.resets.one", ("when", when), ("how", how)) : T.Get("limits.resets.nth", ("number", n), ("when", when), ("how", how));
    }

    /// <summary>The legend entry of a reset line: a short upright line in the warning color, as the chart draws it.</summary>
    private static Control ResetKey() => new StackPanel
    {
        Orientation = Avalonia.Layout.Orientation.Horizontal,
        Spacing = Space.S,
        Margin = new Thickness(0, 0, Space.XL, Space.XS),
        Children =
        {
            new Border
            {
                Width = Sizes.LogoS,
                VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center,
                Child = new Border
                {
                    Width = Stroke.Medium,
                    Height = Sizes.Dot,
                    HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Center
                }.Themed(Border.BackgroundProperty, WarningMark)
            },
            Txt(T.Get("limits.resets.expires"), TextSize.Description, false, Muted)
        }
    };
}
