// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using Avalonia;
using Avalonia.Media;

namespace AiStackprint.Ui;

/// <summary>The pace chart's weekly reset line, and the 5-hour view's weekly pace: the weekly view's lines, on the 5-hour scale.</summary>
internal sealed partial class PaceChart
{
    /// <summary>Dash pattern (in line widths) of the week's reset line inside the 5-hour view.</summary>
    public static readonly double[] ResetDash = [4, 3];

    private readonly (double From, double To)? _weekly;
    private readonly DateTime? _weeklyReset;

    /// <summary>The week's reset when it falls inside this 5-hour window: the weekly pace ends there.</summary>
    private DateTime? WeeklyResetHere => _weeklyReset is { } r && r > _p.Start && r < _p.End ? r : null;

    /// <summary>
    /// The 5-hour view only, when the 5-hour window ends after the week resets: a vertical line where the week resets, named "Weekly reset",
    /// from 0 up to the 100 % line (never above it). No other reset gets a line: the chart's right end is the reset.
    /// </summary>
    private void WeeklyReset(DrawingContext c, double bottom)
    {
        if (WeeklyResetHere is not { } r)
        {
            return;
        }

        var pen = new Pen(Brush(W.Muted), Stroke.Thin, new DashStyle(ResetDash, 0));
        c.DrawLine(pen, new Point(X(r), Y(100)), new Point(X(r), bottom));
        var t = Text("Weekly reset", W.Muted);
        var x = X(r) + LabelGap + t.Width <= Bounds.Width - Right ? X(r) + LabelGap : X(r) - LabelGap - t.Width;   // beside the line, under 100 %: clear of the "Limit" time above it
        c.DrawText(t, new Point(x, Y(100) + (LabelGap / 2)));
    }

    /// <summary>The weekly pace on the 5-hour scale, up to the week's reset; a note at the edge when it is off this window's scale.</summary>
    private void WeeklyPace(DrawingContext c, double bottom, double right)
    {
        if (_weekly is not { } wk || WeeklyAt(WeeklyResetHere ?? _p.End) is not { } atEnd)
        {
            return;
        }

        var end = WeeklyResetHere ?? _p.End;
        using (c.PushClip(new Rect(Left, Top, Bounds.Width - Left - Right, Y(0) - Top)))
        {
            c.DrawLine(new Pen(Brush(WeekKey), PaceWidth, new DashStyle(PaceDash, 0)), new Point(X(_p.Start), Unclamped(wk.From)), new Point(X(end), Unclamped(atEnd)));
        }

        var below = Math.Max(wk.From, atEnd) < 0;
        var off = below ? "Weekly pace is below this window: the week is ahead of it"
            : Math.Min(wk.From, atEnd) > Top100 ? "Weekly pace is above this window: the week has room to spare" : null;
        if (off != null)
        {
            var t = Text(off, W.Muted);
            c.DrawText(t, below ? new Point(right - t.Width - LabelGap, bottom - t.Height - (LabelGap / 2)) : new Point(Left + LabelGap, Top + (LabelGap / 2)));   // above: top left, clear of "Limit" and "Reset"
        }
    }

    /// <summary>The weekly pace on the 5-hour scale at a time; null without it, or after the week's reset.</summary>
    private double? WeeklyAt(DateTime t) =>
        _weekly is { } wk && (WeeklyResetHere is not { } r || t <= r) ? wk.From + ((wk.To - wk.From) * (t - _p.Start) / (_p.End - _p.Start)) : null;
}
