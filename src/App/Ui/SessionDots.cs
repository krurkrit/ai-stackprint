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
/// "Every session" on the Logs page: one dot per session in a column per weekday (Monday first), spread sideways so dots do not sit on each other, its height the
/// session's length in minutes or its tokens. Outliers stand out; a tip names the session and a click opens it in the log viewer.
/// </summary>
internal sealed class SessionDots : Control
{
    private const double Left = 44, Right = 8, Top = 10, Bottom = 22, PlotHeight = 180, Dot = 3.5, Reach = 7, DotOpacity = 0.7, KeptOpacity = 0.35;
    private const int Days = 7;

    private readonly List<SessionUse> _sessions;
    private readonly bool _tokens;
    private readonly Action<SessionUse> _open;
    private readonly AxisScale _axis;
    private SessionUse? _over;

    /// <param name="tokens">The height is tokens; false: minutes.</param>
    public SessionDots(List<SessionUse> sessions, bool tokens, Action<SessionUse> open)
    {
        _sessions = sessions;
        _tokens = tokens;
        _open = open;
        _axis = AxisScale.For(sessions.Count == 0 ? 1 : sessions.Max(Value), whole: tokens);
        ActualThemeVariantChanged += (_, _) => InvalidateVisual();
        Avalonia.Automation.AutomationProperties.SetName(this, $"{sessions.Count} sessions by weekday, by {(tokens ? "tokens" : "minutes")}");
    }

    private double Value(SessionUse s) => _tokens ? s.Tokens : s.Minutes;

    /// <summary>A session the usage archive keeps: its log file is gone (no path), so it cannot be opened.</summary>
    public static bool Kept(SessionUse s) => s.Path.Length == 0;

    protected override Size MeasureOverride(Size availableSize) =>
        new(double.IsInfinity(availableSize.Width) ? Widths.Legend * 2 : availableSize.Width, Top + PlotHeight + Bottom);

    private IBrush Brush(string key) => this.TryFindResource(key, ActualThemeVariant, out var b) && b is IBrush brush ? brush : Brushes.Gray;

    private FormattedText Label(string s, string key) =>
        new(s, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, new Typeface(Ui.Theme.Font, FontStyle.Normal, W.Body), W.Size(TextSize.Tiny), Brush(key));

    private double ColumnWidth => (Bounds.Width - Left - Right) / Days;

    private Point At(SessionUse s)
    {
        var day = UsageHours.Weekday(DateOnly.FromDateTime(s.Start));
        var x = Left + (ColumnWidth * (day + 0.1 + (0.8 * UsageHours.Jitter(Kept(s) ? s.Start.Ticks.ToString(CultureInfo.InvariantCulture) : s.Path))));
        var y = Top + PlotHeight - (Value(s) / _axis.Top * PlotHeight);
        return new(x, y);
    }

    public override void Render(DrawingContext context)
    {
        if (Bounds.Width <= Left + Right)
        {
            return;
        }

        var grid = new Pen(Brush(W.BorderKey), Stroke.Thin);
        var bottom = Top + PlotHeight;
        for (var i = 0; i <= _axis.Sections; i++)
        {
            var y = bottom - (PlotHeight * i / _axis.Sections);
            context.DrawLine(grid, new Point(Left, y), new Point(Bounds.Width - Right, y));
            var t = Label(_axis.Label(i), W.Muted);
            context.DrawText(t, new Point(Left - Space.S - t.Width, y - (t.Height / 2)));
        }

        var names = Enumerable.Range(0, Days).Select(i => CultureInfo.CurrentCulture.DateTimeFormat.GetAbbreviatedDayName((DayOfWeek)((i + 1) % Days))).ToList();
        for (var d = 0; d < Days; d++)
        {
            var t = Label(names[d], W.Muted);
            context.DrawText(t, new Point(Left + (ColumnWidth * (d + 0.5)) - (t.Width / 2), bottom + Space.XS));
        }

        var fill = Brush(W.ChartKey(1));
        foreach (var (kept, opacity) in new[] { (false, DotOpacity), (true, KeptOpacity) })
        {
            using (context.PushOpacity(opacity))
            {
                foreach (var s in _sessions.Where(s => s != _over && Kept(s) == kept))
                {
                    context.DrawEllipse(fill, null, At(s), Dot, Dot);
                }
            }
        }

        if (_over != null)
        {
            context.DrawEllipse(fill, new Pen(Brush(W.Text), Stroke.Medium), At(_over), Dot + Stroke.Thin, Dot + Stroke.Thin);
        }
    }

    private SessionUse? Nearest(Point p) =>
        _sessions.Select(s => (S: s, D: (At(s) - p).X * (At(s) - p).X + (At(s) - p).Y * (At(s) - p).Y)).Where(t => t.D <= Reach * Reach).OrderBy(t => t.D).Select(t => t.S).FirstOrDefault();

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        var hit = Nearest(e.GetPosition(this));
        if (hit == _over)
        {
            return;
        }

        _over = hit;
        Cursor = hit == null || Kept(hit) ? null : W.Hand;
        ToolTip.SetTip(this, hit == null ? null : $"{hit.Start.ToString("ddd d MMM HH:mm", CultureInfo.CurrentCulture)} · {UsageView.Minutes(hit.Minutes)} · {UsageCard.Fmt(hit.Tokens)} tokens · {UsageMap.Name(hit.Project)}\n" + (Kept(hit) ? "Kept by AI Stackprint: the conversation is gone" : "Click to open"));
        InvalidateVisual();
    }

    protected override void OnPointerExited(PointerEventArgs e)
    {
        base.OnPointerExited(e);
        _over = null;
        Cursor = null;
        ToolTip.SetTip(this, null);
        InvalidateVisual();
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        if (e.InitialPressMouseButton == MouseButton.Left && Nearest(e.GetPosition(this)) is { } s && !Kept(s))
        {
            _open(s);
        }
    }
}
