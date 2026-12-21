// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

using Avalonia;
using Avalonia.Media;

namespace AiStackprint.Ui;

/// <summary>Your use as the pace charts draw it (<see cref="PaceChart"/> and <see cref="ResetChart"/>): the readings joined up, smooth but never past a reading.</summary>
internal static class UseLine
{
    /// <summary>The fill under the line: this opaque at the line, none at the axis.</summary>
    private const double FillOpacity = 0.30;

    private const double FlatMin = 24;   // a value that lasts this many pixels or more is drawn flat (idle); shorter repeats are joined to the next value

    /// <summary>The readings joined up; the stretch from the reset to the first reading (not measured) is thin and dashed.</summary>
    public static void Draw(DrawingContext c, IReadOnlyList<PacePoint> pts, Func<DateTime, double> x, Func<double, double> y, IBrush brush, double? axis = null)
    {
        if (pts.Count > 1 && !pts[0].Measured)
        {
            c.DrawLine(new Pen(brush, Stroke.Thin, new DashStyle([2, 2], 0)), new Point(x(pts[0].At), y(pts[0].Used)), new Point(x(pts[1].At), y(pts[1].Used)));
        }

        var measured = pts.Where(p => p.Measured).ToList();
        if (measured.Count < 2)
        {
            return;
        }

        var geo = new StreamGeometry();
        using (var g = geo.Open())
        {
            g.BeginFigure(new Point(x(measured[0].At), y(measured[0].Used)), false);
            var steps = MonotoneCurve.Steps([.. measured.Select(p => (x(p.At), y(p.Used)))], FlatMin);   // whole-percent readings: join where the value changes, not every repeat
            foreach (var s in MonotoneCurve.Segments(steps))
            {
                g.CubicBezierTo(new Point(s.C1X, s.C1Y), new Point(s.C2X, s.C2Y), new Point(s.X, s.Y));   // smooth, but never above or below the readings it joins
            }

            g.EndFigure(false);
        }

        if (axis is { } bottom && brush is ISolidColorBrush solid)
        {
            Fill(c, measured, x, y, solid.Color, bottom);
        }

        c.DrawGeometry(null, new Pen(brush, Stroke.Medium, lineCap: PenLineCap.Round, lineJoin: PenLineJoin.Round), geo);
    }

    /// <summary>The area between the line and the x axis, from the line's color at the top (the highest reading) to clear at the axis.</summary>
    private static void Fill(DrawingContext c, IReadOnlyList<PacePoint> measured, Func<DateTime, double> x, Func<double, double> y, Color color, double axis)
    {
        var first = new Point(x(measured[0].At), y(measured[0].Used));
        var last = new Point(x(measured[^1].At), y(measured[^1].Used));
        var area = new StreamGeometry();
        using (var g = area.Open())
        {
            g.BeginFigure(new Point(first.X, axis), true);
            g.LineTo(first);
            foreach (var s in MonotoneCurve.Segments(MonotoneCurve.Steps([.. measured.Select(p => (x(p.At), y(p.Used)))], FlatMin)))
            {
                g.CubicBezierTo(new Point(s.C1X, s.C1Y), new Point(s.C2X, s.C2Y), new Point(s.X, s.Y));
            }

            g.LineTo(new Point(last.X, axis));
            g.EndFigure(true);
        }

        var top = Math.Min(first.Y, measured.Min(p => y(p.Used)));
        var fill = new LinearGradientBrush
        {
            StartPoint = new RelativePoint(0, top, RelativeUnit.Absolute),
            EndPoint = new RelativePoint(0, axis, RelativeUnit.Absolute),
            GradientStops = [new GradientStop(Color.FromArgb((byte)(255 * FillOpacity), color.R, color.G, color.B), 0), new GradientStop(Color.FromArgb(0, color.R, color.G, color.B), 1)]
        };
        c.DrawGeometry(fill, null, area);
    }
}
