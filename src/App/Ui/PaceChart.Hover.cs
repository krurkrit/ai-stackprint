// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using Avalonia;
using Avalonia.Media;

namespace AiStackprint.Ui;

/// <summary>The pace chart under the pointer: a line, and a box with the time, the paces and the use there.</summary>
internal sealed partial class PaceChart
{
    /// <summary>Under the pointer: a line, and a box with the time, the even pace, and the use there (or the forecast after now).</summary>
    private void Hover(DrawingContext c, double bottom)
    {
        if (_hover is not { } x)
        {
            return;
        }

        var t = TimeAt(x);
        c.DrawLine(new Pen(Brush(W.Muted), Stroke.Thin), new Point(x, Top), new Point(x, bottom));
        var pace = Math.Clamp((t - _p.Start) / (_p.End - _p.Start) * 100, 0, 100);
        var lines = new List<string> { When(t), T.Get("limits.hover.pace", ("window", LimitNames.Window(_p.Name)), ("percent", pace.ToString("0"))) };
        if (WeeklyAt(t) is >= 0 and var wk)
        {
            lines.Add(T.Get("limits.hover.pace", ("window", T.Get("limits.window.weekly")), ("percent", $"{wk:0}")));
        }

        if (t <= _p.Now)
        {
            lines.Add(T.Get("limits.hover.used", ("percent", $"{UsedAt(t):0}")));
        }
        else
        {
            lines.Add(T.Get("limits.hover.forecast", ("percent", Math.Min(100, _p.Used + _p.PerHour * (t - _p.Now).TotalHours).ToString("0"))));
        }

        var texts = lines.Select((s, i) => Text(s, W.Text, i == 0)).ToList();
        double w = texts.Max(v => v.Width) + TipPad * 2, h = texts.Sum(v => v.Height) + TipPad * 2;
        var left = x + TipGap + w > Bounds.Width ? x - TipGap - w : x + TipGap;
        var box = new Rect(left, Top, w, h);
        c.DrawRectangle(Brush(W.Surface), new Pen(Brush(W.BorderKey), Stroke.Thin), box, Radius.M, Radius.M);
        var y = Top + TipPad;
        foreach (var v in texts)
        {
            c.DrawText(v, new Point(left + TipPad, y));
            y += v.Height;
        }
    }

    /// <summary>Use at a time: between the two readings around it, on a straight line.</summary>
    private double UsedAt(DateTime t)
    {
        var pts = _p.Points;
        for (var i = 1; i < pts.Count; i++)
        {
            if (pts[i].At >= t)
            {
                var span = (pts[i].At - pts[i - 1].At).TotalSeconds;
                return span <= 0 ? pts[i].Used : pts[i - 1].Used + (pts[i].Used - pts[i - 1].Used) * (t - pts[i - 1].At).TotalSeconds / span;
            }
        }

        return _p.Used;
    }
}
