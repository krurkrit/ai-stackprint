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
/// Models › Value: a dot per model, price (log scale, USD per 1M tokens) across, intelligence score up, the trend line dashed through them. A dot in its provider's
/// color (pale when below the line), a ring round the models in your logs; a tip names the model and a click opens it in the Catalog.
/// </summary>
internal sealed class ValueChart : Control
{
    private const double Left = 40, Right = 12, Top = 14, Bottom = 24, ChartWidth = 600, PlotHeight = 320, Dot = 5.5, Ring = 9, Reach = 10, BelowOpacity = 0.55, LineOpacity = 0.7;
    private const double Dash = 5, Gap = 4;

    private readonly ValueMap _map;
    private readonly Func<string, int> _color;
    private readonly Action<ValuePoint> _open;
    private readonly double _x0, _x1, _y0, _y1;
    private readonly double[] _priceTicks;
    private readonly double[] _scoreTicks;
    private ValuePoint? _over;

    /// <param name="color">The color slot (1..8) of a provider.</param>
    public ValueChart(ValueMap map, Func<string, int> color, Action<ValuePoint> open)
    {
        _map = map;
        _color = color;
        _open = open;
        var lo = map.Points.Min(p => p.Price);
        var hi = map.Points.Max(p => p.Price);
        _priceTicks = Ticks(lo / 1.6, hi * 1.6);
        _x0 = Math.Log10(_priceTicks[0]);
        _x1 = Math.Log10(_priceTicks[^1]);
        _y0 = Math.Floor((map.Points.Min(p => p.Score) - 2) / 10) * 10;
        _y1 = Math.Max(_y0 + 10, Math.Ceiling((map.Points.Max(p => p.Score) + 2) / 10) * 10);
        _scoreTicks = [.. Enumerable.Range(0, (int)((_y1 - _y0) / 10) + 1).Select(i => _y0 + (i * 10))];
        ActualThemeVariantChanged += (_, _) => InvalidateVisual();
        Avalonia.Automation.AutomationProperties.SetName(this, $"{map.Points.Count} models, price against intelligence score");
    }

    /// <summary>The 1-2-5 prices (…, 0.5, 1, 2, 5, 10, …) that cover a range, the first below and the last above its ends.</summary>
    internal static double[] Ticks(double lo, double hi)
    {
        var ticks = new List<double>();
        for (var e = (int)Math.Floor(Math.Log10(lo)) - 1; e <= (int)Math.Ceiling(Math.Log10(hi)); e++)
        {
            ticks.AddRange(new[] { 1.0, 2.0, 5.0 }.Select(m => m * Math.Pow(10, e)));
        }

        var first = ticks.LastOrDefault(t => t <= lo);
        var last = ticks.FirstOrDefault(t => t >= hi);
        return [.. ticks.Where(t => t >= first && t <= last)];
    }

    protected override Size MeasureOverride(Size availableSize) => new(Math.Min(ChartWidth, double.IsInfinity(availableSize.Width) ? ChartWidth : availableSize.Width), Top + PlotHeight + Bottom);

    private IBrush Brush(string key) => this.TryFindResource(key, ActualThemeVariant, out var b) && b is IBrush brush ? brush : Brushes.Gray;

    private FormattedText Label(string s, string key) =>
        new(s, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, new Typeface(Ui.Theme.Font, FontStyle.Normal, W.Body), W.Size(TextSize.Tiny), Brush(key));

    private double PlotWidth => Bounds.Width - Left - Right;

    private double X(double price) => Left + ((Math.Log10(price) - _x0) / (_x1 - _x0) * PlotWidth);

    private double Y(double score) => Top + ((1 - ((score - _y0) / (_y1 - _y0))) * PlotHeight);

    private Point At(ValuePoint p) => new(X(p.Price), Y(p.Score));

    internal static string Money(double price) => "$" + price.ToString(price % 1 == 0 ? "0" : "0.00", CultureInfo.InvariantCulture);

    public override void Render(DrawingContext context)
    {
        if (Bounds.Width <= Left + Right)
        {
            return;
        }

        var grid = new Pen(Brush(W.BorderKey), Stroke.Thin);
        var bottom = Top + PlotHeight;
        foreach (var t in _priceTicks)
        {
            context.DrawLine(grid, new Point(X(t), Top), new Point(X(t), bottom));
            var l = Label(Money(t), W.Muted);
            context.DrawText(l, new Point(X(t) - (l.Width / 2), bottom + Space.XS));
        }

        foreach (var s in _scoreTicks)
        {
            context.DrawLine(grid, new Point(Left, Y(s)), new Point(Bounds.Width - Right, Y(s)));
            var l = Label(s.ToString("0", CultureInfo.InvariantCulture), W.Muted);
            context.DrawText(l, new Point(Left - Space.S - l.Width, Y(s) - (l.Height / 2)));
        }

        if (_map.HasLine)
        {
            using (context.PushOpacity(LineOpacity))
            {
                var pen = new Pen(Brush(W.Muted), Stroke.Medium, new DashStyle([Dash, Gap], 0));
                context.DrawLine(pen, new Point(X(_priceTicks[0]), Y(_map.Fit(_priceTicks[0]))), new Point(X(_priceTicks[^1]), Y(_map.Fit(_priceTicks[^1]))));
            }
        }

        var ring = new Pen(Brush(W.Text), Stroke.Medium);
        foreach (var p in _map.Points)
        {
            var c = At(p);
            if (p.Used)
            {
                context.DrawEllipse(null, ring, c, Ring, Ring);
            }

            using (context.PushOpacity(!_map.HasLine || p.Gap >= 0 ? 1 : BelowOpacity))
            {
                context.DrawEllipse(Brush(W.ChartKey(_color(p.Provider))), p == _over ? new Pen(Brush(W.Text), Stroke.Thin) : null, c, Dot, Dot);
            }
        }
    }

    private ValuePoint? Nearest(Point at) =>
        _map.Points.Select(p => (P: p, D: (At(p) - at).X * (At(p) - at).X + (At(p) - at).Y * (At(p) - at).Y)).Where(t => t.D <= Reach * Reach).OrderBy(t => t.D).Select(t => t.P).FirstOrDefault();

    internal static string Tip(ValuePoint p, bool line) =>
        $"{p.Key} · {ModelsView.ProviderName(p.Provider)}\n{Money(p.Price)} per 1M tokens · score {p.Score.ToString("0.#", CultureInfo.InvariantCulture)}" +
        (line ? $"\n{(p.Gap >= 0 ? "Above" : "Below")} the line by {Math.Abs(p.Gap).ToString("0", CultureInfo.InvariantCulture)} points" : "") +
        (p.Used ? "\nIn your logs" : "") + "\nClick to open in the Catalog";

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        var hit = Nearest(e.GetPosition(this));
        if (hit == _over)
        {
            return;
        }

        _over = hit;
        Cursor = hit == null ? null : W.Hand;
        ToolTip.SetTip(this, hit == null ? null : Tip(hit, _map.HasLine));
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
        if (e.InitialPressMouseButton == MouseButton.Left && Nearest(e.GetPosition(this)) is { } p)
        {
            _open(p);
        }
    }
}
