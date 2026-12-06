// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Globalization;

using AiStackprint.Services;

using Avalonia;
using Avalonia.Media;

namespace AiStackprint.Ui;

/// <summary>Where the three columns' bars and the ribbons between them go for one width.</summary>
internal sealed partial class FlowChart
{
    /// <summary>Where everything is for one width: the node bars of each column, each ribbon (apps to kinds first, then kinds to levels), and the kinds' labels.</summary>
    private sealed record Layout(double Height, List<Rect> Apps, List<Rect> Kinds, List<Rect> Levels, List<Ribbon> Bands, List<Rect> KindLabels);

    private Layout Build(double width)
    {
        if (_layout is { } done && Math.Abs(width - _layoutWidth) < 0.5)
        {
            return done;
        }

        // Each side as wide as its longest name and count, so the ribbons take the rest of the width
        double Room(IEnumerable<ToolkitNode> nodes) =>
            Math.Ceiling(nodes.Select(n => Text(n.Name + " · " + n.Count.ToString("N0", CultureInfo.CurrentCulture), W.Text).Width).DefaultIfEmpty(0).Max() + Space.M);
        double xa = Room(_flow.Apps), xl = Math.Max(Math.Round(width - Room(_flow.Levels) - NodeWidth), xa + NodeWidth + Widths.Legend), xk = Math.Round((xa + xl) / 2);
        var total = Math.Max(_flow.Ribbons.Sum(r => r.Count), 1);
        var nodes = Math.Max(_flow.Apps.Count, Math.Max(_flow.Kinds.Count, _flow.Levels.Count));
        var height = Math.Clamp(total + Space.XL * (nodes - 1), Heights.Chart, Heights.Viewer);
        var scale = (height - Space.XL * (nodes - 1)) / total;

        // A node is as tall as its ribbons; each column is centred against the tallest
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
        var levelBands = _flow.Levels.Select(l => Band(_flow.Places.Where(p => p.Level == l.Id).Sum(p => p.Count))).ToList();
        height = new[] { Extent(appBands), Extent(kindBands), Extent(levelBands) }.Max();   // as tall as the tallest column, so nothing hangs below the last bar
        var apps = Stack(appBands, xa, height);
        var kinds = Stack(kindBands, xk, height);
        var levels = Stack(levelBands, xl, height);

        // A label is centred on its bar, so beside a thin first or last bar it reaches past the chart: make room for it
        var half = Text("0", W.Text).Height / 2;
        var columns = new[] { apps, kinds, levels }.Where(c => c.Count > 0).ToList();
        double above = Math.Max(half - columns.Min(c => c[0].Height) / 2, 0), below = Math.Max(half - columns.Min(c => c[^1].Height) / 2, 0);
        Rect Down(Rect r) => r.Translate(new Vector(0, above));
        apps = [.. apps.Select(Down)];
        kinds = [.. kinds.Select(Down)];
        levels = [.. levels.Select(Down)];
        height += above + below;

        var bands = new List<Ribbon>();
        var left = apps.Select(a => a.Top).ToList();
        var into = kinds.Select(k => k.Top).ToList();
        for (var n = 0; n < _flow.Ribbons.Count; n++)
        {
            var r = _flow.Ribbons[n];
            var k = Kind(r.Kind);
            var h = Band(r.Count);
            bands.Add(Between(xa + NodeWidth, 0, left[r.AppIndex], xk, NodeWidth / 2, into[k], h, k, false));   // runs on under the kind's bar, so no seam shows
            left[r.AppIndex] += h;
            into[k] += h;
        }

        // A kind's ribbons to the levels leave from the middle of its bar: a server shared by apps comes in more than once and leaves once
        var from = kinds.Select((k, i) => k.Top + (k.Height - _flow.Places.Where(p => p.Kind == _flow.Kinds[i].Id).Sum(p => Band(p.Count))) / 2).ToList();
        var to = levels.Select(l => l.Top).ToList();
        foreach (var p in _flow.Places)
        {
            int k = Kind(p.Kind), l = _flow.Levels.ToList().FindIndex(v => v.Id == p.Level);
            var h = Band(p.Count);
            bands.Add(Between(xk + NodeWidth, NodeWidth / 2, from[k], xl, 0, to[l], h, k, true));   // stops at the level's bar: its border color lets a ribbon under it show through
            from[k] += h;
            to[l] += h;
        }

        var labels = kinds.Select((r, i) =>
        {
            var line = Text(KindLabel(i, _flow.Kinds[i].Count), W.Text);
            return new Rect(r.Right + Space.S, r.Center.Y - line.Height / 2 - Space.XXS, line.Width + Space.S * 2, line.Height + Space.XXS * 2);
        }).ToList();
        _layoutWidth = width;
        return _layout = new Layout(height, apps, kinds, levels, bands, labels);
    }

    private int Kind(string key) => _flow.Kinds.ToList().FindIndex(f => f.Id == key);

    /// <summary>
    /// A ribbon <paramref name="h"/> tall from (<paramref name="x1"/>, <paramref name="y1"/>) to (<paramref name="x2"/>, <paramref name="y2"/>); it is drawn on
    /// <paramref name="back"/> under the bar it leaves and <paramref name="on"/> under the bar it reaches. Into a kind its fade rises toward the kind;
    /// out of a kind (<paramref name="leaving"/>) it is full at the kind and fades over the first half of its way.
    /// </summary>
    private static Ribbon Between(double x1, double back, double y1, double x2, double on, double y2, double h, int kind, bool leaving)
    {
        var mid = (x1 + x2) / 2;
        Geometry Outline(double start, double end)
        {
            var shape = new StreamGeometry();
            using var g = shape.Open();
            g.BeginFigure(new Point(start, y1), true);
            g.LineTo(new Point(x1, y1));
            g.CubicBezierTo(new Point(mid, y1), new Point(mid, y2), new Point(x2, y2));
            g.LineTo(new Point(end, y2));
            g.LineTo(new Point(end, y2 + h));
            g.LineTo(new Point(x2, y2 + h));
            g.CubicBezierTo(new Point(mid, y2 + h), new Point(mid, y1 + h), new Point(x1, y1 + h));
            g.LineTo(new Point(start, y1 + h));
            g.EndFigure(true);
            return shape;
        }

        var (fadeFrom, fadeTo) = FadeSpan(x1, x2, (y1 + y2 + h) / 2, leaving);
        return new Ribbon(Outline(x1, x2), Outline(x1 - back, x2 + on), kind, fadeFrom, fadeTo, leaving);
    }
}
