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
/// Models › Value: cost per task (log scale, USD) across, intelligence score up, the top left quarter shaded green (more score for less money). A dot per picked
/// run in its provider's color with its name beside it, a ring round the models in your logs; the Pareto line, dotted, runs through the best of all runs, picked
/// or not. A click joins the runs of that model at its effort levels; a model with one run opens in the Catalog.
/// </summary>
internal sealed partial class ValueChart : Control
{
    private const double Left = 40, Right = 12, Top = 14, Bottom = 24, ChartWidth = 600, PlotHeight = 420, Dot = 5.5, Ring = 9, Reach = 10, UnpickedOpacity = 0.35, DullOpacity = 0.35;
    internal const double Dash = 1, Gap = 3;   // the Pareto line's dots, also in the legend

    /// <summary>The label of each quarter of the plot, and whether it is the right and the lower one.</summary>
    internal static (string Name, bool Right, bool Low)[] QuarterNames =>
    [
        (T.Get("models.quarter.lowCostHigh"), false, false), (T.Get("models.quarter.highCostHigh"), true, false),
        (T.Get("models.quarter.lowCostLow"), false, true), (T.Get("models.quarter.highCostLow"), true, true)
    ];

    private const byte ZoneFrom = 70, ZoneTo = 10;   // the green zone's opacity at the top left corner and at its far corner

    private readonly ValueMap _map;
    private readonly Func<string, int> _color;
    private readonly Action<ValuePoint> _open;
    private readonly double _x0, _x1, _y0, _y1;
    private readonly double[] _costTicks;
    private readonly double[] _scoreTicks;
    private ValuePoint? _over;
    private string? _joined;
    private IReadOnlySet<string> _picked;

    /// <summary>Joins the effort levels of <paramref name="model"/> and scrolls the chart into view: a table row under the chart shows where it is.</summary>
    public void Show(string model)
    {
        _joined = model;
        Joined?.Invoke(_joined);
        InvalidateVisual();
        this.BringIntoView();
    }

    /// <summary>The model whose effort levels are joined, or null.</summary>
    internal string? JoinedModel => _joined;

    /// <summary>Told the model whose effort levels are joined, or null.</summary>
    public Action<string?>? Joined { get; set; }

    /// <param name="color">The color slot (1..8) of a provider.</param>
    public ValueChart(ValueMap map, Func<string, int> color, Action<ValuePoint> open)
    {
        _map = map;
        _color = color;
        _open = open;
        _picked = map.BestRuns();
        var lo = map.Points.Min(p => p.Cost);
        var hi = map.Points.Max(p => p.Cost);
        _costTicks = Ticks(lo / 1.6, hi * 1.6);
        _x0 = Math.Log10(_costTicks[0]);
        _x1 = Math.Log10(_costTicks[^1]);
        _y0 = Math.Floor((map.Points.Min(p => p.Score) - 2) / 10) * 10;
        _y1 = Math.Max(_y0 + 10, Math.Ceiling((map.Points.Max(p => p.Score) + 2) / 10) * 10);
        _scoreTicks = [.. Enumerable.Range(0, (int)((_y1 - _y0) / 10) + 1).Select(i => _y0 + (i * 10))];
        ActualThemeVariantChanged += (_, _) => InvalidateVisual();
        Avalonia.Automation.AutomationProperties.SetName(this, T.Get("models.chart.name", ("count", map.Points.Count)));
    }

    /// <summary>The 1-2-5 steps (…, 0.5, 1, 2, 5, 10, …) that cover a range, the first below and the last above its ends.</summary>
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
        new(s, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, W.Face(TextSize.ChartLabel), W.Size(TextSize.ChartLabel), Brush(key));

    private double PlotWidth => Bounds.Width - Left - Right;

    private double X(double cost) => Left + ((Math.Log10(cost) - _x0) / (_x1 - _x0) * PlotWidth);

    private double Y(double score) => Top + ((1 - ((score - _y0) / (_y1 - _y0))) * PlotHeight);

    private Point At(ValuePoint p) => new(X(p.Cost), Y(p.Score));

    internal static string Money(double cost) => "$" + cost.ToString(cost % 1 == 0 ? "0" : cost >= 0.1 ? "0.00" : "0.###", CultureInfo.InvariantCulture);

    private ValuePoint? Nearest(Point at) =>
        Visible.Select(p => (P: p, D: (At(p) - at).X * (At(p) - at).X + (At(p) - at).Y * (At(p) - at).Y)).Where(t => t.D <= Reach * Reach).OrderBy(t => t.D).Select(t => t.P).FirstOrDefault();

    internal static string Tip(ValuePoint p) =>
        $"{p.Name} · {ModelNames.Provider(p.Provider)}\n" + T.Get("models.tip.score", ("cost", Money(p.Cost)), ("score", p.Score.ToString("0.#", CultureInfo.InvariantCulture))) + "\n" +
        (p.Gap <= 0 ? T.Get("models.tip.onLine") : T.Get("models.tip.underLine", ("count", (int)Math.Round(p.Gap)))) +
        (p.Used ? "\n" + T.Get("models.tip.used") : "");

    /// <summary>A click joins the model's runs (again: no longer); a model with one run opens in the Catalog, when it is there.</summary>
    internal void Pick(ValuePoint p)
    {
        if (_map.Runs(p.Model).Count > 1)
        {
            _joined = _joined == p.Model ? null : p.Model;
            Joined?.Invoke(_joined);
            InvalidateVisual();
        }
        else if (p.Key != null)
        {
            _open(p);
        }
    }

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
        ToolTip.SetTip(this, hit == null ? null : Tip(hit));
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
            Pick(p);
        }
    }
}
