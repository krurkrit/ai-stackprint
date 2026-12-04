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
/// The "Apps" chart (<see cref="AppToolkit"/>): an app on the left per node, a kind on the right per node, and between them a ribbon
/// per app and kind whose width is the count. A ribbon under the pointer comes to full color, the others dim, and a tip says what it is;
/// a click opens the list of that kind for that app.
/// </summary>
internal sealed class FlowChart : Control
{
    private const double NodeWidth = Sizes.Bar, Rest = 0.34, Dim = 0.10, Hot = 0.9, MinBand = 1, TwoLines = 30;

    private readonly AppToolkit _flow;
    private readonly Action<ToolkitRibbon> _open;
    private Layout? _layout;
    private double _layoutWidth;
    private int _hot = -1;
    private double _time = 1;   // the entrance, 0 to 1: ribbons sweep in app by app while the numbers count up; 1 = drawn complete

    /// <summary>Where everything is for one width: the node bars, and a ribbon's outline and its two ends.</summary>
    private sealed record Layout(double Height, List<Rect> Apps, List<Rect> Kinds, List<(Geometry Shape, int Kind)> Bands);

    public FlowChart(AppToolkit flow, Action<ToolkitRibbon> open)
    {
        _flow = flow;
        _open = open;
        ClipToBounds = false;
        Focusable = true;
        ActualThemeVariantChanged += (_, _) => InvalidateVisual();
        Avalonia.Automation.AutomationProperties.SetName(this, $"Apps: {flow.Apps.Sum(a => a.Count)} items in {flow.Apps.Count} app nodes");
    }

    /// <summary>Plays the entrance the first time <paramref name="data"/> (what the chart shows) is new: each app's ribbons sweep in from the left one app after the other, and the counts count up.</summary>
    internal void Enter(string data) => Motion.Play(this, data, t =>
    {
        _time = t;
        InvalidateVisual();
    }, () =>
    {
        _time = 1;
        InvalidateVisual();
    });

    private const double Overlap = 0.5;   // an app's ribbons take half the time; the apps start spread over the other half

    private static double Ease(double t) => 1 - Math.Pow(1 - Math.Clamp(t, 0, 1), 3);

    /// <summary>How far a ribbon has swept (0 to 1): its app starts a little after the one above it.</summary>
    internal static double Sweep(double time, int app, int apps) => Ease((time - (apps <= 1 ? 0 : (1 - Overlap) * app / (apps - 1))) / Overlap);

    /// <summary>A count on its way up while the entrance plays.</summary>
    private int Shown(int n) => _time >= 1 ? n : (int)Math.Round(n * Ease(_time));

    /// <summary>The ribbon's text: "Claude Code → Skills: 84".</summary>
    internal static string Tip(AppToolkit flow, ToolkitRibbon r) => $"{flow.Apps[r.AppIndex].Name} → {AppToolkit.KindName(r.Kind)}: {r.Count.ToString("N0", CultureInfo.CurrentCulture)}";

    /// <summary>The kind node's second line: its count, and "shared by up to N apps" when a server serves several.</summary>
    internal static string KindLine(AppToolkit flow, ToolkitNode k, int? shown = null) =>
        (shown ?? k.Count).ToString("N0", CultureInfo.CurrentCulture) + (flow.Shared(k.Id!) ? $" · shared by up to {flow.Ribbons.Count(r => r.Kind == k.Id)} apps" : "");

    protected override Size MeasureOverride(Size availableSize)
    {
        var w = double.IsInfinity(availableSize.Width) ? Widths.Legend * 3 : availableSize.Width;
        return new(w, Build(w).Height);
    }

    protected override void OnSizeChanged(SizeChangedEventArgs e)
    {
        base.OnSizeChanged(e);
        InvalidateVisual();
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        var p = e.GetPosition(this);
        var hot = IndexAt(p);
        if (hot != _hot)
        {
            _hot = hot;
            ToolTip.SetTip(this, hot < 0 ? null : Tip(_flow, _flow.Ribbons[hot]));
            Cursor = hot < 0 ? null : W.Hand;
            InvalidateVisual();
        }
    }

    private int IndexAt(Point p) => Build(Bounds.Width).Bands.FindLastIndex(b => b.Shape.FillContains(p));

    /// <summary>The ribbon at a point of the chart, or null.</summary>
    internal ToolkitRibbon? RibbonAt(Point p) => IndexAt(p) is var i and >= 0 ? _flow.Ribbons[i] : null;

    /// <summary>The middle of a ribbon, where the pointer is surely over it.</summary>
    internal Point Middle(ToolkitRibbon r) => Build(Bounds.Width).Bands[_flow.Ribbons.ToList().IndexOf(r)].Shape.Bounds.Center;

    /// <summary>Keys: the arrows move from ribbon to ribbon, Enter or Space opens the list of the one in front, Escape lets go.</summary>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        var n = _flow.Ribbons.Count;
        var next = e.Key switch
        {
            Key.Down or Key.Right => _hot < 0 ? 0 : (_hot + 1) % n,
            Key.Up or Key.Left => _hot < 0 ? n - 1 : (_hot + n - 1) % n,
            Key.Escape => -1,
            _ => int.MinValue,
        };
        if (next != int.MinValue)
        {
            Focus(next);
            e.Handled = true;
        }
        else if (e.Key is Key.Enter or Key.Space && _hot >= 0)
        {
            _open(_flow.Ribbons[_hot]);
            e.Handled = true;
        }
    }

    /// <summary>The ribbon in front (by key or pointer), or -1: it comes to full color and its tip shows.</summary>
    internal void Focus(int index)
    {
        _hot = index;
        ToolTip.SetTip(this, index < 0 ? null : Tip(_flow, _flow.Ribbons[index]));
        InvalidateVisual();
    }

    protected override void OnLostFocus(FocusChangedEventArgs e)
    {
        base.OnLostFocus(e);
        Focus(-1);
    }

    protected override void OnPointerExited(PointerEventArgs e)
    {
        base.OnPointerExited(e);
        _hot = -1;
        ToolTip.SetTip(this, null);
        Cursor = null;
        InvalidateVisual();
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        if (_hot >= 0)
        {
            _open(_flow.Ribbons[_hot]);
        }
    }

    /// <summary>The colour key of a kind: its place in <see cref="AppToolkit.KindKeys"/>, so a kind keeps its colour whatever its size.</summary>
    internal static string KindKey(string kind) => W.ChartKey(Array.IndexOf(AppToolkit.KindKeys, kind) + 1);

    private IBrush Brush(string key) => this.TryFindResource(key, ActualThemeVariant, out var b) && b is IBrush brush ? brush : Brushes.Gray;

    private FormattedText Text(string s, string key, bool bold = false, double size = TextSize.Caption) =>
        new(s, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, new Typeface(Ui.Theme.Font, FontStyle.Normal, bold ? W.Emphasis : W.Body), W.Size(size), Brush(key));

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
        List<Rect> Stack(IEnumerable<double> heights, double x)
        {
            var list = heights.ToList();
            var y = Math.Max((height - list.Sum() - Space.XL * (list.Count - 1)) / 2, 0);
            var rects = new List<Rect>();
            foreach (var h in list)
            {
                rects.Add(new Rect(x, y, NodeWidth, h));
                y += h + Space.XL;
            }

            return rects;
        }

        var apps = Stack(_flow.Apps.Select((_, i) => Band(_flow.Ribbons.Where(r => r.AppIndex == i).Sum(r => r.Count))), edge);
        var kinds = Stack(_flow.Kinds.Select(k => Band(_flow.Ribbons.Where(r => r.Kind == k.Id).Sum(r => r.Count))), x2);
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
            Label(context, layout.Apps[i], _flow.Apps[i].Name, Shown(_flow.Apps[i].Count).ToString("N0", CultureInfo.CurrentCulture) + (_flow.Apps[i].Folded > 0 ? $" in {_flow.Apps[i].Folded} apps" : ""), false);
        }

        for (var i = 0; i < _flow.Kinds.Count; i++)
        {
            context.DrawRectangle(Brush(KindKey(_flow.Kinds[i].Id!)), null, layout.Kinds[i], Radius.XS, Radius.XS);
            Label(context, layout.Kinds[i], _flow.Kinds[i].Name, KindLine(_flow, _flow.Kinds[i], Shown(_flow.Kinds[i].Count)), true);
        }
    }

    /// <summary>A node's name and count beside its bar: two lines when the bar is tall enough, else one.</summary>
    private void Label(DrawingContext c, Rect bar, string name, string count, bool right)
    {
        var first = Text(name, W.Text, true);
        var second = Text(count, W.Muted);
        var one = bar.Height < TwoLines;
        var line = Text(name + " · " + count, W.Text);
        double w = one ? line.Width : Math.Max(first.Width, second.Width), h = one ? line.Height : first.Height + second.Height;
        var x = right ? bar.Right + Space.M : bar.Left - Space.M - w;
        var y = bar.Center.Y - h / 2;
        if (one)
        {
            c.DrawText(line, new Point(x, y));
            return;
        }

        c.DrawText(first, new Point(right ? x : x + w - first.Width, y));
        c.DrawText(second, new Point(right ? x : x + w - second.Width, y + first.Height));
    }
}
