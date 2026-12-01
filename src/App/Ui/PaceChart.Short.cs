// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using Avalonia;
using Avalonia.Media;

namespace AiStackprint.Ui;

/// <summary>The weekly view's 5-hour window: its band and its pace line.</summary>
internal sealed partial class PaceChart
{
    /// <summary>The short window as a band, named above it; returns where the name is.</summary>
    private Rect? Short(DrawingContext c)
    {
        if (_p.Short is not { } s)
        {
            return null;
        }

        double x0 = Math.Max(X(s.Start), Left), x1 = Math.Min(X(s.End), Bounds.Width - Right);
        using (c.PushOpacity(BandOpacity))
        {
            c.FillRectangle(Brush(FiveKey), new Rect(x0, Top, Math.Max(0, x1 - x0), Y(0) - Top));
        }

        var name = Text(s.Name, W.Muted);
        var at = new Point((x0 + x1 - name.Width) / 2, Top - name.Height);
        c.DrawText(name, at);
        return new Rect(at, new Size(name.Width, name.Height));
    }

    /// <summary>
    /// The short window's pace line (its whole quota used by its reset), over your use so it shows where both run together. It starts one window
    /// before the band and runs on at the same slope until it reaches 100 % of the week: full 5-hour windows back to back, nonstop, end the week
    /// there. It stops at the plot's edges.
    /// </summary>
    private void ShortLine(DrawingContext c)
    {
        if (_p.Short is not { } s || s.Line(_p.Used) is not { } line)
        {
            return;
        }

        var rise = line.To - line.From;
        if (rise <= 0)
        {
            return;
        }

        var span = s.End - s.Start;
        var full = s.Start + span * Math.Max(1, (100 - line.From) / rise);   // where it reaches 100 %, at least the band's end
        using (c.PushClip(new Rect(Left, Top, Bounds.Width - Left - Right, Y(0) - Top)))
        {
            c.DrawLine(new Pen(Brush(FiveKey), PaceWidth, new DashStyle(PaceDash, 0)),
                new Point(X(s.Start - span), Unclamped(line.From - rise)), new Point(X(full), Unclamped(line.From + rise * (full - s.Start) / span)));
        }
    }
}
