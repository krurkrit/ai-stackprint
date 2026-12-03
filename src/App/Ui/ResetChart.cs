// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Globalization;

using AiStackprint.Services;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;

using static AiStackprint.Ui.PaceChart;

namespace AiStackprint.Ui;

/// <summary>
/// The limit resets chart: the weekly chart's scale (one week across the view, 0 to 100 % up, the same margins and height), but as many days long as the
/// last reset's expiry, scrolled sideways. It draws your use up to now, the weekly pace of each week, a vertical line at every reset's expiry with its
/// date and time on top, and, with two or more resets, the even pace to each expiry (<see cref="ResetPlan"/>).
/// </summary>
internal sealed class ResetChart : Control
{
    private const double WheelDays = 0.5, EdgeGap = 4, DayOpacity = 0.35;

    private readonly LimitPace _p;
    private readonly IReadOnlyList<ResetLine> _lines;
    private double _scroll;

    public ResetChart(LimitPace pace, IReadOnlyList<ResetLine> lines)
    {
        _p = pace;
        _lines = lines;
        var last = lines.Count == 0 ? 0 : (lines[^1].Reset.ExpiresAt - pace.Start).TotalDays;
        ViewDays = (pace.End - pace.Start).TotalDays;
        Days = Math.Max(ViewDays, Math.Ceiling(last + 0.5));
        ClipToBounds = false;
        ActualThemeVariantChanged += (_, _) => InvalidateVisual();
        Avalonia.Automation.AutomationProperties.SetName(this, $"Limit resets: {lines.Count} to use before {(lines.Count == 0 ? "they expire" : lines[0].Reset.ExpiresAt.ToString("ddd d MMM HH:mm", CultureInfo.CurrentCulture))}");
    }

    /// <summary>Days across the view (the weekly window) and in all.</summary>
    public double ViewDays { get; }
    public double Days { get; }

    /// <summary>Days scrolled off the left; changes redraw and are announced to the scroll bar.</summary>
    public double Scroll
    {
        get => _scroll;
        set
        {
            var v = Math.Clamp(value, 0, Days - ViewDays);
            if (Math.Abs(v - _scroll) > 1e-9)
            {
                _scroll = v;
                InvalidateVisual();
                ScrollChanged?.Invoke(v);
            }
        }
    }

    public event Action<double>? ScrollChanged;

    protected override Size MeasureOverride(Size availableSize)
    {
        var w = double.IsInfinity(availableSize.Width) ? Widths.Legend * 2 : availableSize.Width;
        return new(w, HeightFor(w));
    }

    protected override void OnPointerWheelChanged(PointerWheelEventArgs e)
    {
        base.OnPointerWheelChanged(e);
        if (e.Delta.X == 0 && !e.KeyModifiers.HasFlag(KeyModifiers.Shift))
        {
            return;   // a plain wheel scrolls the page
        }

        var before = _scroll;
        Scroll -= (e.Delta.X + e.Delta.Y) * WheelDays;
        e.Handled = Math.Abs(_scroll - before) > double.Epsilon;
    }

    private IBrush Brush(string key) => this.TryFindResource(key, ActualThemeVariant, out var b) && b is IBrush brush ? brush : Brushes.Gray;

    private FormattedText Text(string s, string key, bool bold = false) =>
        new(s, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, new Typeface(Ui.Theme.Font, FontStyle.Normal, bold ? W.Emphasis : W.Body), W.Size(TextSize.Caption), Brush(key));

    private double PerDay => (Bounds.Width - Left - Right) / ViewDays;
    private double Day(DateTime t) => (t - _p.Start).TotalDays;
    private double X(DateTime t) => Left + ((Day(t) - _scroll) * PerDay);
    private double Y(double pct) => Top + ((1 - (Math.Clamp(pct, 0, Top100) / Top100)) * (Bounds.Height - Top - Bottom));

    /// <summary>"Sun 13 Dec 05:30".</summary>
    internal static string When(DateTime t) => t.ToString("ddd d MMM HH:mm", CultureInfo.CurrentCulture);

    public override void Render(DrawingContext context)
    {
        var c = context;
        if (Bounds.Width <= Left + Right || ViewDays <= 0)
        {
            return;
        }

        double bottom = Y(0), right = Bounds.Width - Right;
        var grid = new Pen(Brush(W.BorderKey), Stroke.Thin);
        for (var p = 0; p <= 100; p += 25)
        {
            c.DrawLine(grid, new Point(Left, Y(p)), new Point(right, Y(p)));
            var t = Text($"{p}%", W.Muted);
            c.DrawText(t, new Point(Left - LabelGap - t.Width, Y(p) - t.Height / 2));
        }

        using (c.PushClip(new Rect(Left, 0, right - Left, Bounds.Height)))
        {
            DayTicks(c, bottom, right);
            WeeklyPaces(c, bottom, right);
            ResetPaces(c);
            ResetLines(c, bottom, right);
            UseLine.Draw(c, _p.Points, X, Y, Brush(UseKey));
            using (c.PushOpacity(NowOpacity))
            {
                c.DrawLine(new Pen(Brush(W.Muted), Stroke.Thin), new Point(X(_p.Now), Top), new Point(X(_p.Now), bottom));
            }

            c.DrawEllipse(Brush(UseKey), new Pen(Brush(W.Surface), Stroke.Medium), new Point(X(_p.Now), Y(_p.Used)), EndDot, EndDot);
        }

        Pinned(c, right);
    }

    /// <summary>A dotted line at each midnight, up to the 100 % line, and the day's name at noon (not when it would run off the plot).</summary>
    private void DayTicks(DrawingContext c, double bottom, double right)
    {
        var pen = new Pen(Brush(W.Muted), Stroke.Thin, new DashStyle(DayDash, 0));
        var tick = new Pen(Brush(W.BorderKey), Stroke.Thin);
        for (var t = _p.Start.Date.AddDays(1); Day(t) < Days; t = t.AddDays(1))
        {
            if (X(t) < Left - 1 || X(t) > right + 1)
            {
                continue;
            }

            using (c.PushOpacity(DayOpacity))
            {
                c.DrawLine(pen, new Point(X(t), Y(100)), new Point(X(t), bottom));
            }

            c.DrawLine(tick, new Point(X(t), bottom), new Point(X(t), bottom + LabelGap / 2));
            var name = Text(t.ToString("ddd", CultureInfo.CurrentCulture), W.Muted);
            var at = X(t.AddHours(12)) - name.Width / 2;
            if (at >= Left && at + name.Width <= right)
            {
                c.DrawText(name, new Point(at, bottom + LabelGap / 2));
            }
        }
    }

    /// <summary>The weekly pace of every week in view: 0 % at its start to 100 % at its reset, thin and dashed, with "Reset" at the end.</summary>
    private void WeeklyPaces(DrawingContext c, double bottom, double right)
    {
        var even = new Pen(Brush(WeekKey), PaceWidth, new DashStyle(PaceDash, 0));
        var week = _p.End - _p.Start;
        for (var s = _p.Start; Day(s) < Days; s += week)
        {
            c.DrawLine(even, new Point(X(s), bottom), new Point(X(s + week), Y(100)));
            var t = Text("Reset", W.Muted);
            var x = X(s + week) - t.Width;
            if (x >= Left && x + t.Width <= right)
            {
                c.DrawText(t, new Point(x, Y(100) - t.Height - LabelGap / 2));
            }
        }
    }

    /// <summary>With two resets or more: the even pace from the weekly reset before each expiry to 100 % at it (one reset needs no line: the weekly pace and its line say it).</summary>
    private void ResetPaces(DrawingContext c)
    {
        if (_lines.Count < 2)
        {
            return;
        }

        var pen = new Pen(Brush(FiveKey), PaceWidth, new DashStyle(PaceDash, 0));
        foreach (var l in _lines)
        {
            c.DrawLine(pen, new Point(X(l.From), Y(0)), new Point(X(l.Reset.ExpiresAt), Y(100)));
        }
    }

    /// <summary>A vertical line at each expiry with its date and time above it: use the reset before this line.</summary>
    private void ResetLines(DrawingContext c, double bottom, double right)
    {
        var pen = new Pen(Brush(W.WarningMark), Stroke.Medium);
        foreach (var l in _lines)
        {
            var x = X(l.Reset.ExpiresAt);
            if (x < Left || x > right)
            {
                continue;
            }

            var t = Text(When(l.Reset.ExpiresAt), W.WarningKey, true);
            c.DrawLine(pen, new Point(x, t.Height + EdgeGap), new Point(x, bottom));
            c.DrawText(t, new Point(Math.Clamp(x - t.Width / 2, Left, right - t.Width), 0));
        }
    }

    /// <summary>When no reset line is in view, the next one to the right keeps its date and time at the edge, with an arrow, until you scroll to it.</summary>
    private void Pinned(DrawingContext c, double right)
    {
        if (_lines.Any(l => X(l.Reset.ExpiresAt) >= Left && X(l.Reset.ExpiresAt) <= right) || _lines.FirstOrDefault(l => X(l.Reset.ExpiresAt) > right) is not { } next)
        {
            return;
        }

        var t = Text($"{When(next.Reset.ExpiresAt)} ▸", W.WarningKey, true);
        c.DrawText(t, new Point(right - t.Width, 0));
    }
}
