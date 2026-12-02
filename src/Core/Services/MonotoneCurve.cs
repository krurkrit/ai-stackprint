// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>One cubic Bézier piece of a smooth line: two control points, then the point it ends at.</summary>
public readonly record struct CurveSegment(double C1X, double C1Y, double C2X, double C2Y, double X, double Y);

/// <summary>
/// A smooth line through points that never overshoots them (monotone cubic interpolation, as d3's curveMonotoneX): between two readings the line
/// stays between their values, so a use line never shows a dip or a peak that was not measured. Points go left to right.
/// </summary>
public static class MonotoneCurve
{
    /// <summary>
    /// Readings in whole percents repeat a value for a while (15, 15, 15, 16 …): joined one by one they draw stairs. This keeps the point where each value starts,
    /// and also where it ends when it lasts at least <paramref name="minFlat"/> along x (an idle stretch stays flat), plus the first and last point.
    /// </summary>
    public static List<(double X, double Y)> Steps(IReadOnlyList<(double X, double Y)> p, double minFlat)
    {
        var res = new List<(double X, double Y)>();
        for (var i = 0; i < p.Count; i++)
        {
            var starts = i == 0 || !Same(p[i].Y, p[i - 1].Y);
            var ends = i == p.Count - 1 || !Same(p[i].Y, p[i + 1].Y);
            if (starts || i == p.Count - 1)
            {
                res.Add(p[i]);
            }
            else if (ends)
            {
                var from = i;
                while (from > 0 && Same(p[from - 1].Y, p[i].Y))
                {
                    from--;
                }

                // The flat is drawn to a quarter of minFlat before the next value (it held there: the last reading said so), so the rise eases in instead of starting with a tick
                var end = Math.Min(p[i].X, (i + 1 < p.Count ? p[i + 1].X : p[i].X) - minFlat / 4);
                if (end - p[from].X >= minFlat)
                {
                    res.Add((end, p[i].Y));
                }
            }
        }

        return res;
    }

    /// <summary>The same reading: the y of equal percents, so equal up to rounding.</summary>
    private static bool Same(double a, double b) => Math.Abs(a - b) < 1e-9;

    /// <summary>The Bézier pieces from the first point to each next one; empty with fewer than two points.</summary>
    public static List<CurveSegment> Segments(IReadOnlyList<(double X, double Y)> p)
    {
        var res = new List<CurveSegment>();
        if (p.Count < 2)
        {
            return res;
        }

        var n = p.Count;
        var h = new double[n - 1];
        var d = new double[n - 1];   // slope of each piece
        for (var k = 0; k < n - 1; k++)
        {
            h[k] = p[k + 1].X - p[k].X;
            d[k] = h[k] > 0 ? (p[k + 1].Y - p[k].Y) / h[k] : 0;
        }

        var m = new double[n];   // tangent at each point
        m[0] = d[0];
        m[n - 1] = d[n - 2];
        for (var k = 1; k < n - 1; k++)
        {
            // Steffen's limit: the tangent is 0 at a peak or a dip, else no steeper than twice the gentler side, so the curve keeps to the points' range
            var pk = h[k - 1] + h[k] > 0 ? (d[k - 1] * h[k] + d[k] * h[k - 1]) / (h[k - 1] + h[k]) : 0;
            m[k] = (Math.Sign(d[k - 1]) + Math.Sign(d[k])) * Math.Min(Math.Min(Math.Abs(d[k - 1]), Math.Abs(d[k])), 0.5 * Math.Abs(pk));
        }

        for (var k = 0; k < n - 1; k++)
        {
            var third = h[k] / 3;
            res.Add(new(p[k].X + third, p[k].Y + m[k] * third, p[k + 1].X - third, p[k + 1].Y - m[k + 1] * third, p[k + 1].X, p[k + 1].Y));
        }

        return res;
    }
}
