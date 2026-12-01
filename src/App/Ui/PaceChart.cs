// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Globalization;

using AiStackprint.Services;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;

namespace AiStackprint.Ui;

/// <summary>
/// The pace chart of a limit window (<see cref="LimitPace"/>): percent used from its start to its reset, the even pace (100 % at the reset),
/// the short window's pace inside it, and the forecast at the recent pace. Under the pointer a line shows the time, the pace and the use there.
/// </summary>
internal sealed partial class PaceChart : Control
{
    private const double Left = 40, Right = 8, Top = 16, Bottom = 26, LabelGap = 6, EndDot = 4.5, FullDot = 4, BandOpacity = 0.10, Top100 = 110;

    /// <summary>The "Now" line is a faint guide; the legend draws its key the same.</summary>
    public const double NowOpacity = 0.5;
    private const double TipPad = 8, TipGap = 12;
    private const double FlatMin = 24;   // a value that lasts this many pixels or more is drawn flat (idle); shorter repeats are joined to the next value

    /// <summary>Height for a width (the example's 680 × 300), between <see cref="Heights.Chart"/> and <see cref="MaxHeightFor"/>.</summary>
    private const double Aspect = 300.0 / 680, MaxHeightFor = 360;

    /// <summary>
    /// The same in both views: your use, "Now" and the forecast and the weekly pace in chart color 1, the 5-hour pace (and its band) in chart
    /// color 2; the line says what (use solid, pace dashed and thin, forecast dotted).
    /// </summary>
    public static readonly string WeekKey = W.ChartKey(1), FiveKey = W.ChartKey(2);

    /// <summary>Your use, "Now" and the forecast: the same color in both views.</summary>
    public static readonly string UseKey = WeekKey;

    /// <summary>This view's own even pace: the weekly pace in the weekly view, the 5-hour pace in the 5-hour view.</summary>
    private string PaceKey => _zoomed ? FiveKey : WeekKey;

    /// <summary>Dash patterns (in line widths, so the pace dashes are the same length in pixels at 1 px) of a pace line (either window) and the forecast; the legend draws the same.</summary>
    public static readonly double[] PaceDash = [6, 4], ForecastDash = [0.5, 2];

    /// <summary>The pace lines (weekly and short window) are guides: thin, under the 2 px lines of your use and its forecast.</summary>
    public const double PaceWidth = Stroke.Thin;

    private readonly LimitPace _p;
    private double? _hover;

    /// <summary>Whether this is the 5-hour view: <see cref="LimitPace"/> of the short window, its even pace drawn as the 5-hour pace.</summary>
    private readonly bool _zoomed;

    /// <param name="weekly">
    /// The 5-hour view (<paramref name="pace"/> is the 5-hour window's): the weekly even pace on the 5-hour scale from the window's start to its
    /// reset (<see cref="ShortPace.WeeklyLine"/>; null while the 5-hour share is not known). Null with <paramref name="zoomed"/> false: the weekly view.
    /// </param>
    /// <param name="weeklyReset">The 5-hour view: when the week resets; inside this window it gets its own reset line, and the weekly pace stops there.</param>
    public PaceChart(LimitPace pace, bool zoomed = false, (double From, double To)? weekly = null, DateTime? weeklyReset = null)
    {
        _p = pace;
        _zoomed = zoomed;
        _weekly = weekly;
        _weeklyReset = weeklyReset;
        ClipToBounds = false;
        ActualThemeVariantChanged += (_, _) => InvalidateVisual();
        Avalonia.Automation.AutomationProperties.SetName(this, $"{pace.Name} use: {pace.Used:0}% used, even pace {pace.PaceNow:0}%, resets {pace.End:ddd HH:mm}");
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        var w = double.IsInfinity(availableSize.Width) ? Widths.Legend * 2 : availableSize.Width;
        return new(w, Math.Clamp(w * Aspect, Heights.Chart, MaxHeightFor));
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        var x = e.GetPosition(this).X;
        _hover = x >= Left && x <= Bounds.Width - Right ? x : null;
        InvalidateVisual();
    }

    protected override void OnPointerExited(PointerEventArgs e)
    {
        base.OnPointerExited(e);
        _hover = null;
        InvalidateVisual();
    }

    private IBrush Brush(string key) => this.TryFindResource(key, ActualThemeVariant, out var b) && b is IBrush brush ? brush : Brushes.Gray;

    /// <summary>A time on the chart: with the day in a window of days, the time alone in a window of hours.</summary>
    private string When(DateTime t) => t.ToString((_p.End - _p.Start).TotalDays >= 2 ? "ddd HH:mm" : "HH:mm", CultureInfo.CurrentCulture);

    private double X(DateTime t) => Left + (t - _p.Start) / (_p.End - _p.Start) * (Bounds.Width - Left - Right);
    private DateTime T(double x) => _p.Start + (x - Left) / (Bounds.Width - Left - Right) * (_p.End - _p.Start);
    private double Y(double pct) => Unclamped(Math.Clamp(pct, 0, Top100));

    /// <summary>The height of a percent past the plot too, for a line that keeps its slope and is clipped at the edges.</summary>
    private double Unclamped(double pct) => Top + (1 - pct / Top100) * (Bounds.Height - Top - Bottom);

    private FormattedText Text(string s, string key, bool bold = false) =>
        new(s, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, new Typeface(Ui.Theme.Font, FontStyle.Normal, bold ? W.Emphasis : W.Body), W.Size(TextSize.Caption), Brush(key));

    public override void Render(DrawingContext context)
    {
        var c = context;
        if (Bounds.Width <= Left + Right)
        {
            return;
        }

        var grid = new Pen(Brush(W.BorderKey), Stroke.Thin);
        double bottom = Y(0), right = Bounds.Width - Right;
        for (var p = 0; p <= 100; p += 25)
        {
            c.DrawLine(grid, new Point(Left, Y(p)), new Point(right, Y(p)));
            var t = Text($"{p}%", W.Muted);
            c.DrawText(t, new Point(Left - LabelGap - t.Width, Y(p) - t.Height / 2));
        }

        Ticks(c, bottom);
        var shortName = Short(c);
        var even = new Pen(Brush(PaceKey), PaceWidth, new DashStyle(PaceDash, 0));
        c.DrawLine(even, new Point(X(_p.Start), Y(0)), new Point(X(_p.End), Y(100)));
        WeeklyReset(c, bottom);
        WeeklyPace(c, bottom, right);

        // Forecast: from now at the recent pace, to the limit or the reset
        var end = _p.FullAt ?? _p.End;
        var at = _p.Used + _p.PerHour * (end - _p.Now).TotalHours;
        c.DrawLine(new Pen(Brush(UseKey), Stroke.Medium, new DashStyle(ForecastDash, 0), PenLineCap.Round), new Point(X(_p.Now), Y(_p.Used)), new Point(X(end), Y(Math.Min(at, 100))));
        Rect? limit = null;
        if (_p.FullAt is { } full && full < _p.End)
        {
            c.DrawEllipse(Brush(W.WarningMark), new Pen(Brush(W.Surface), Stroke.Medium), new Point(X(full), Y(100)), FullDot, FullDot);
            var t = Text($"Limit {When(full)}", W.WarningKey, true);
            var at100 = new Point(Math.Clamp(X(full) - t.Width / 2, Left, right - t.Width), Y(100) - t.Height - LabelGap);
            c.DrawText(t, at100);
            limit = new Rect(at100, new Size(t.Width, t.Height));
        }

        ResetLabel(c, shortName, limit);

        Use(c);
        ShortLine(c);
        var now = new Pen(Brush(W.Muted), Stroke.Thin);
        using (c.PushOpacity(NowOpacity))
        {
            c.DrawLine(now, new Point(X(_p.Now), Top), new Point(X(_p.Now), bottom));
        }

        c.DrawEllipse(Brush(UseKey), new Pen(Brush(W.Surface), Stroke.Medium), new Point(X(_p.Now), Y(_p.Used)), EndDot, EndDot);
        Hover(c, bottom);
    }

    /// <summary>Dash pattern (in line widths) of the dotted line at each midnight that separates the days (each hour in the 5-hour view).</summary>
    public static readonly double[] DayDash = [2, 6];

    /// <summary>The day and hour lines are faint guides, behind every line of the chart.</summary>
    private const double DayOpacity = 0.35;

    /// <summary>Day names under each day of a long window (hours for a short one), and a dotted line up to the 100 % line at each midnight (each hour in a short one).</summary>
    private void Ticks(DrawingContext c, double bottom)
    {
        var pen = new Pen(Brush(W.BorderKey), Stroke.Thin);
        var day = new Pen(Brush(W.Muted), Stroke.Thin, new DashStyle(DayDash, 0));   // the border color is too close to the dark card's
        var days = (_p.End - _p.Start).TotalDays >= 2;
        var step = days ? TimeSpan.FromDays(1) : TimeSpan.FromHours(1);
        var t = days ? _p.Start.Date.AddDays(1) : _p.Start.Date.AddHours(_p.Start.Hour + 1);
        for (; t < _p.End; t += step)
        {
            if (!days || t.TimeOfDay == TimeSpan.Zero)
            {
                using (c.PushOpacity(DayOpacity))
                {
                    c.DrawLine(day, new Point(X(t), Y(100)), new Point(X(t), bottom));   // up to the 100 % line, never above it
                }
            }

            c.DrawLine(pen, new Point(X(t), bottom), new Point(X(t), bottom + LabelGap / 2));
            var mid = days ? t.AddHours(12) : t;
            if (mid < _p.End)
            {
                var label = Text(days ? t.ToString("ddd", CultureInfo.CurrentCulture) : t.ToString("HH:mm", CultureInfo.CurrentCulture), W.Muted);
                c.DrawText(label, new Point(X(mid) - label.Width / 2, bottom + LabelGap / 2));
            }
        }
    }

    /// <summary>
    /// "Reset" at the end of the weekly even pace (100 % at the reset, the right end): above it, or under it when that would leave the chart or
    /// cover another label (the 5-hour window's name, the "Limit" time). It sits under the 5-hour name, so the two never run together.
    /// </summary>
    private void ResetLabel(DrawingContext c, params Rect?[] others)
    {
        var t = Text("Reset", W.Muted);
        var y = Y(100);
        var above = new Rect(Bounds.Width - Right - t.Width, y - t.Height - LabelGap / 2, t.Width, t.Height);
        var spot = above.Top < 0 || others.Any(o => o is { } r && r.Intersects(above)) ? above.WithY(y + LabelGap / 2) : above;
        c.DrawText(t, spot.TopLeft);
    }

    /// <summary>Your use: the readings joined up; the stretch from the reset to the first reading (not measured) is thin.</summary>
    private void Use(DrawingContext c)
    {
        var pts = _p.Points;
        if (pts.Count > 1 && !pts[0].Measured)
        {
            c.DrawLine(new Pen(Brush(UseKey), Stroke.Thin, new DashStyle([2, 2], 0)), new Point(X(pts[0].At), Y(pts[0].Used)), new Point(X(pts[1].At), Y(pts[1].Used)));
        }

        var measured = pts.Where(p => p.Measured).ToList();
        if (measured.Count < 2)
        {
            return;
        }

        var geo = new StreamGeometry();
        using (var g = geo.Open())
        {
            g.BeginFigure(new Point(X(measured[0].At), Y(measured[0].Used)), false);
            var steps = MonotoneCurve.Steps([.. measured.Select(p => (X(p.At), Y(p.Used)))], FlatMin);   // whole-percent readings: join where the value changes, not every repeat
            foreach (var s in MonotoneCurve.Segments(steps))
            {
                g.CubicBezierTo(new Point(s.C1X, s.C1Y), new Point(s.C2X, s.C2Y), new Point(s.X, s.Y));   // smooth, but never above or below the readings it joins
            }

            g.EndFigure(false);
        }

        c.DrawGeometry(null, new Pen(Brush(UseKey), Stroke.Medium, lineCap: PenLineCap.Round, lineJoin: PenLineJoin.Round), geo);
    }
}
