// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Globalization;

using AiStackprint.Services;

using Avalonia;
using Avalonia.Media;

namespace AiStackprint.Ui;

/// <summary>What <see cref="ValueChart"/> draws.</summary>
internal sealed partial class ValueChart
{
    /// <summary>The runs to draw, by name; the Pareto line and a joined model's runs are drawn besides.</summary>
    internal IReadOnlySet<string> Picked
    {
        get => _picked;
        set
        {
            _picked = value;
            _joined = null;
            Joined?.Invoke(null);
            InvalidateVisual();
        }
    }

    /// <summary>The picked runs, those on the Pareto line and those of the joined model.</summary>
    private IEnumerable<ValuePoint> Visible => _map.Points.Where(p => _picked.Contains(p.Name) || p.Gap <= 0 || p.Model == _joined);

    public override void Render(DrawingContext context)
    {
        if (Bounds.Width <= Left + Right)
        {
            return;
        }

        Zone(context);
        Axes(context);
        foreach (var (text, spot) in Quarters())
        {
            context.DrawText(text, spot.TopLeft);
        }

        Join(context, _map.Front, new Pen(Brush(W.Text), Stroke.Medium, new DashStyle([Dash, Gap], 0), PenLineCap.Round));
        Join(context, _joined == null ? [] : _map.Runs(_joined), new Pen(Brush(W.Text), Stroke.Medium));
        Dots(context);
        Names(context);
    }

    /// <summary>The most attractive quarter, top left: more score for less money.</summary>
    private void Zone(DrawingContext context)
    {
        if (Brush(W.SuccessMark) is not ISolidColorBrush { Color: var c })
        {
            return;
        }

        var fade = new LinearGradientBrush
        {
            StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
            EndPoint = new RelativePoint(1, 1, RelativeUnit.Relative),
            GradientStops = { new GradientStop(Color.FromArgb(ZoneFrom, c.R, c.G, c.B), 0), new GradientStop(Color.FromArgb(ZoneTo, c.R, c.G, c.B), 1) }
        };
        context.DrawRectangle(fade, null, new Rect(Left, Top, PlotWidth / 2, PlotHeight / 2));
        using (context.PushOpacity(DullOpacity))
        {
            context.DrawRectangle(Brush(W.BorderKey), null, new Rect(Left + (PlotWidth / 2), Top + (PlotHeight / 2), PlotWidth / 2, PlotHeight / 2));   // the least attractive quarter
        }
    }

    /// <summary>What each quarter of the plot means, in its outer corner.</summary>
    private IEnumerable<(FormattedText Text, Rect Spot)> Quarters()
    {
        foreach (var (name, right, low) in QuarterNames)
        {
            var l = Label(name, W.Muted);
            yield return (l, new Rect(right ? Left + PlotWidth - Space.S - l.Width : Left + Space.S, low ? Top + PlotHeight - Space.S - l.Height : Top + Space.S, l.Width, l.Height));
        }
    }

    /// <summary>No grid across the plot, as on Artificial Analysis: the two axes with a tick at each labelled value.</summary>
    private void Axes(DrawingContext context)
    {
        var axis = new Pen(Brush(W.BorderKey), Stroke.Thin);
        var bottom = Top + PlotHeight;
        context.DrawLine(axis, new Point(Left, Top), new Point(Left, bottom));
        context.DrawLine(axis, new Point(Left, bottom), new Point(Bounds.Width - Right, bottom));
        foreach (var s in _scoreTicks)
        {
            context.DrawLine(axis, new Point(Left - Space.XS, Y(s)), new Point(Left, Y(s)));
            var l = Label(s.ToString("0", CultureInfo.InvariantCulture), W.Muted);
            context.DrawText(l, new Point(Left - Space.S - l.Width, Y(s) - (l.Height / 2)));
        }

        // 1, 2 and 5 of each power of ten are labelled first; 3, 4, 6 and 8 fill in where the chart is wide enough
        var taken = new List<Rect>();
        foreach (var t in CostLabels(_costTicks[0], _costTicks[^1]).OrderBy(t => _costTicks.Contains(t) ? 0 : 1))
        {
            var l = Label(Money(t), W.Muted);
            var spot = new Rect(X(t) - (l.Width / 2), bottom + Space.XS, l.Width, l.Height);
            if (!taken.Any(o => o.Inflate(Space.XS).Intersects(spot)))
            {
                context.DrawLine(axis, new Point(X(t), bottom), new Point(X(t), bottom + Space.XS));
                context.DrawText(l, spot.TopLeft);
                taken.Add(spot);
            }
        }
    }

    /// <summary>Every value an axis label can stand at between two 1-2-5 steps; the steps themselves as they are, so they can be told apart.</summary>
    private IEnumerable<double> CostLabels(double first, double last)
    {
        for (var e = (int)Math.Floor(Math.Log10(first)); e <= (int)Math.Ceiling(Math.Log10(last)); e++)
        {
            foreach (var m in new[] { 3.0, 4.0, 6.0, 8.0 })
            {
                var v = m * Math.Pow(10, e);
                if (v > first && v < last)
                {
                    yield return v;
                }
            }
        }

        foreach (var t in _costTicks)
        {
            yield return t;
        }
    }

    private void Join(DrawingContext context, List<ValuePoint> points, Pen pen)
    {
        for (var i = 1; i < points.Count; i++)
        {
            context.DrawLine(pen, At(points[i - 1]), At(points[i]));
        }
    }

    private void Dots(DrawingContext context)
    {
        var ring = new Pen(Brush(W.Text), Stroke.Medium);
        foreach (var p in Visible)
        {
            var c = At(p);
            var strong = _joined == null ? _picked.Contains(p.Name) : p.Model == _joined;
            if (p.Used && strong)
            {
                context.DrawEllipse(null, ring, c, Ring, Ring);
            }

            using (context.PushOpacity(strong ? 1 : UnpickedOpacity))
            {
                context.DrawEllipse(Brush(W.ChartKey(_color(p.Provider))), p == _over ? new Pen(Brush(W.Text), Stroke.Thin) : null, c, Dot, Dot);
            }
        }
    }

    /// <summary>
    /// The name beside each dot, on the first side where it covers no dot, no other name and no quarter label, one the Pareto line does not cross if there is one:
    /// the joined model's first, then the best scores.
    /// </summary>
    private void Names(DrawingContext context)
    {
        var taken = Visible.Select(p => new Rect(At(p).X - Dot, At(p).Y - Dot, 2 * Dot, 2 * Dot)).Concat(Quarters().Select(q => q.Spot)).ToList();
        var area = new Rect(Left, 0, Math.Max(0, Bounds.Width - Left), Top + PlotHeight);
        var line = _map.Front.Select(At).ToList();
        var named = Visible.Where(p => _joined == null ? _picked.Contains(p.Name) : p.Model == _joined);
        foreach (var p in named.OrderByDescending(p => p.Score))
        {
            var l = Label(RunName(p), _joined == null ? W.Muted : W.Text);
            var at = At(p);
            Point[] sides =
            [
                new(at.X + Ring, at.Y - (l.Height / 2)), new(at.X - Ring - l.Width, at.Y - (l.Height / 2)),
                new(at.X - (l.Width / 2), at.Y - Ring - l.Height), new(at.X - (l.Width / 2), at.Y + Ring)
            ];
            var free = sides.Select(c => new Rect(c.X, c.Y, l.Width, l.Height)).Where(r => area.Contains(r) && !taken.Any(t => t.Intersects(r))).OrderBy(r => Crosses(line, r)).Take(1).ToList();
            foreach (var spot in free)
            {
                context.DrawText(l, spot.TopLeft);
                taken.Add(spot);
            }
        }
    }

    /// <summary>Whether the line through <paramref name="points"/> runs through <paramref name="box"/>.</summary>
    internal static bool Crosses(IReadOnlyList<Point> points, Rect box)
    {
        for (var i = 1; i < points.Count; i++)
        {
            var (a, d) = (points[i - 1], points[i] - points[i - 1]);
            var (from, to) = (0.0, 1.0);   // the part of the segment inside the box, as fractions of it
            if (Narrow(a.X, d.X, box.Left, box.Right, ref from, ref to) && Narrow(a.Y, d.Y, box.Top, box.Bottom, ref from, ref to))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Narrows <paramref name="from"/>..<paramref name="to"/> to where one coordinate lies between <paramref name="low"/> and <paramref name="high"/>.</summary>
    private static bool Narrow(double start, double step, double low, double high, ref double from, ref double to)
    {
        if (step == 0)
        {
            return start > low && start < high;
        }

        var (t1, t2) = ((low - start) / step, (high - start) / step);
        (from, to) = (Math.Max(from, Math.Min(t1, t2)), Math.Min(to, Math.Max(t1, t2)));
        return from < to;
    }

    internal static string RunName(ValuePoint p) => p.Effort == "" ? p.Model : $"{p.Model} ({p.Effort.ToLowerInvariant()})";
}
