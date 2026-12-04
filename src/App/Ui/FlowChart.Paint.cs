// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Globalization;

using Avalonia;
using Avalonia.Media;

namespace AiStackprint.Ui;

/// <summary>Laying out the nodes and ribbons, and drawing them.</summary>
internal sealed partial class FlowChart
{
    private Layout Build(double width)
    {
        if (_layout is { } done && Math.Abs(width - _layoutWidth) < 0.5)
        {
            return done;
        }

        var edge = Widths.Label;   // room for the names on both sides
        double x1 = edge + NodeWidth, x2 = Math.Max(width - edge - NodeWidth, x1 + Widths.Legend);
        var total = Math.Max(_flow.Ribbons.Sum(r => r.Count), 1);
        var nodes = Math.Max(_flow.Apps.Count, _flow.Kinds.Count);
        var height = Math.Clamp(total + Space.XL * (nodes - 1), Heights.Chart, Heights.Viewer);
        var scale = (height - Space.XL * (nodes - 1)) / total;

        // A node is as tall as its ribbons; the kinds are centred against the apps
        double Band(int count) => Math.Max(count * scale, MinBand);
        static double Extent(IEnumerable<double> heights)
        {
            var list = heights.ToList();
            return list.Sum() + Space.XL * (list.Count - 1);
        }

        static List<Rect> Stack(IEnumerable<double> heights, double x, double fill)
        {
            var list = heights.ToList();
            var y = Math.Max((fill - Extent(list)) / 2, 0);
            var rects = new List<Rect>();
            foreach (var h in list)
            {
                rects.Add(new Rect(x, y, NodeWidth, h));
                y += h + Space.XL;
            }

            return rects;
        }

        var appBands = _flow.Apps.Select((_, i) => Band(_flow.Ribbons.Where(r => r.AppIndex == i).Sum(r => r.Count))).ToList();
        var kindBands = _flow.Kinds.Select(k => Band(_flow.Ribbons.Where(r => r.Kind == k.Id).Sum(r => r.Count))).ToList();
        height = Math.Max(Extent(appBands), Extent(kindBands));   // as tall as the taller column, so nothing hangs below the last bar
        var apps = Stack(appBands, edge, height);
        var kinds = Stack(kindBands, x2, height);
        var left = apps.Select(a => a.Top).ToList();
        var right = kinds.Select(k => k.Top).ToList();
        var bands = new List<(Geometry, int)>();
        for (var n = 0; n < _flow.Ribbons.Count; n++)
        {
            var r = _flow.Ribbons[n];
            var k = _flow.Kinds.ToList().FindIndex(f => f.Id == r.Kind);
            var h = Band(r.Count);
            double ya = left[r.AppIndex], yk = right[k];
            left[r.AppIndex] += h;
            right[k] += h;
            var mid = (x1 + x2) / 2;
            var shape = new StreamGeometry();
            using (var g = shape.Open())
            {
                g.BeginFigure(new Point(x1, ya), true);
                g.CubicBezierTo(new Point(mid, ya), new Point(mid, yk), new Point(x2, yk));
                g.LineTo(new Point(x2, yk + h));
                g.CubicBezierTo(new Point(mid, yk + h), new Point(mid, ya + h), new Point(x1, ya + h));
                g.EndFigure(true);
            }

            bands.Add((shape, k));
        }

        _layoutWidth = width;
        return _layout = new Layout(height, apps, kinds, bands);
    }

    public override void Render(DrawingContext context)
    {
        if (Bounds.Width <= Widths.Label * 2 || _flow.Empty)
        {
            return;
        }

        var layout = Build(Bounds.Width);
        for (var n = 0; n < layout.Bands.Count; n++)
        {
            var (shape, kind) = layout.Bands[n];
            var swept = _time >= 1 ? 1 : Sweep(_time, _flow.Ribbons[n].AppIndex, _flow.Apps.Count);
            if (swept <= 0)
            {
                continue;
            }

            var b = shape.Bounds;
            using (context.PushClip(new Rect(b.X, 0, b.Width * swept, layout.Height)))
            using (context.PushOpacity(_hot < 0 ? Rest : n == _hot ? Hot : Dim))
            {
                context.DrawGeometry(Brush(KindKey(_flow.Kinds[kind].Id!)), null, shape);
            }
        }

        for (var i = 0; i < _flow.Apps.Count; i++)
        {
            context.DrawRectangle(Brush(W.Muted), null, layout.Apps[i], Radius.XS, Radius.XS);
            Label(context, layout.Apps[i], _flow.Apps[i].Name, Shown(_flow.Apps[i].Count).ToString("N0", CultureInfo.CurrentCulture), false);
        }

        for (var i = 0; i < _flow.Kinds.Count; i++)
        {
            context.DrawRectangle(Brush(KindKey(_flow.Kinds[i].Id!)), null, layout.Kinds[i], Radius.XS, Radius.XS);
            Label(context, layout.Kinds[i], _flow.Kinds[i].Name, Shown(_flow.Kinds[i].Count).ToString("N0", CultureInfo.CurrentCulture), true);
        }
    }

    /// <summary>A node's name and count on one line beside its bar, every label the same: "Skills · 84".</summary>
    private void Label(DrawingContext c, Rect bar, string name, string count, bool right)
    {
        var line = Text(name + " · " + count, W.Text);
        var x = right ? bar.Right + Space.M : bar.Left - Space.M - line.Width;
        c.DrawText(line, new Point(x, bar.Center.Y - line.Height / 2));
    }
}
