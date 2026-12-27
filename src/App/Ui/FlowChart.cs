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
/// The "Apps" chart (<see cref="AppToolkit"/>): apps on the left, kinds in the middle, levels on the right; a ribbon per app and kind and per kind
/// and level, as wide as its count. A ribbon under the pointer comes to full color, the others dim, and a tip says what it is; over a kind, all its
/// ribbons light up. A click opens the list of that kind, for that app or at that level.
/// </summary>
internal sealed partial class FlowChart : Control
{
    private const double NodeWidth = Sizes.RibbonNode, Rest = 0.40, Dim = 0.10, Hot = 0.9, MinBand = 1;

    private readonly AppToolkit _flow;
    private readonly Action<ToolkitRibbon> _open;
    private readonly Action<ToolkitPlace>? _openPlace;
    private readonly Action<string>? _openKind;
    private Layout? _layout;
    private double _layoutWidth;
    private int _hot = -1;       // the ribbon in front (apps to kinds first, then kinds to levels), or -1
    private int _hotKind = -1;   // the kind under the pointer, or -1
    private double _time = 1;   // the entrance, 0 to 1: ribbons sweep in app by app while the numbers count up; 1 = drawn complete

    public FlowChart(AppToolkit flow, Action<ToolkitRibbon> open, Action<ToolkitPlace>? openPlace = null, Action<string>? openKind = null)
    {
        _flow = flow;
        _open = open;
        _openPlace = openPlace;
        _openKind = openKind;
        ClipToBounds = false;
        Focusable = true;
        ActualThemeVariantChanged += (_, _) => InvalidateVisual();
        Avalonia.Automation.AutomationProperties.SetName(this, T.Get("dashboard.flow.name", ("items", flow.Apps.Sum(a => a.Count)), ("nodes", flow.Apps.Count)));
    }

    /// <summary>Plays the entrance the first time <paramref name="data"/> (what the chart shows) is new: each app's ribbons sweep in from the left one app after the other, then each kind's the same way to the levels, and the counts count up.</summary>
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

    /// <summary>An app's name, or the node of the apps past the first ones (it has no id).</summary>
    private static string AppName(ToolkitNode app) => app.Id == null ? T.Get("dashboard.flow.others") : app.Name;

    private static string LevelName(ToolkitNode level) => Levels.Name(level.Name);

    /// <summary>The ribbon's text: "Claude Code → Skills: 84".</summary>
    internal static string Tip(AppToolkit flow, ToolkitRibbon r) => $"{AppName(flow.Apps[r.AppIndex])} → {ItemNames.Kinds(r.Kind)}: {r.Count.ToString("N0", CultureInfo.CurrentCulture)}";

    /// <summary>A kind-to-level ribbon's text: "Skills → User: 100".</summary>
    internal static string Tip(ToolkitPlace p) => $"{ItemNames.Kinds(p.Kind)} → {Levels.Name(p.Level)}: {p.Count.ToString("N0", CultureInfo.CurrentCulture)}";

    /// <summary>The text of ribbon <paramref name="n"/> of both sets, or of kind <paramref name="kind"/>: "Skills: 161 · User 100, Project 38".</summary>
    private string TipOf(int n, int kind)
    {
        if (n >= 0)
        {
            return n < _flow.Ribbons.Count ? Tip(_flow, _flow.Ribbons[n]) : Tip(_flow.Places[n - _flow.Ribbons.Count]);
        }

        var k = _flow.Kinds[kind];
        var places = _flow.Places.Where(p => p.Kind == k.Id).OrderByDescending(p => p.Count).Select(p => $"{Levels.Name(p.Level)} {p.Count.ToString("N0", CultureInfo.CurrentCulture)}");
        return $"{ItemNames.Kinds(k.Id!)}: {k.Count.ToString("N0", CultureInfo.CurrentCulture)} · {string.Join(", ", places)}";
    }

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
        var layout = Build(Bounds.Width);
        var kind = layout.Kinds.Select((r, i) => r.Union(layout.KindLabels[i])).ToList().FindIndex(r => r.Contains(p));
        var hot = kind >= 0 ? -1 : IndexAt(p);
        if (hot != _hot || kind != _hotKind)
        {
            _hot = hot;
            _hotKind = kind;
            ToolTip.SetTip(this, hot < 0 && kind < 0 ? null : TipOf(hot, kind));
            Cursor = hot < 0 && kind < 0 ? null : W.Hand;
            InvalidateVisual();
        }
    }

    private int IndexAt(Point p) => Build(Bounds.Width).Bands.FindLastIndex(b => b.Shape.FillContains(p));

    /// <summary>Opens what ribbon <paramref name="n"/> of both sets, or kind <paramref name="kind"/>, stands for.</summary>
    private void Open(int n, int kind)
    {
        if (n >= 0 && n < _flow.Ribbons.Count)
        {
            _open(_flow.Ribbons[n]);
        }
        else if (n >= 0)
        {
            _openPlace?.Invoke(_flow.Places[n - _flow.Ribbons.Count]);
        }
        else if (kind >= 0)
        {
            _openKind?.Invoke(_flow.Kinds[kind].Id!);
        }
    }

    /// <summary>The ribbon at a point of the chart, or null.</summary>
    internal ToolkitRibbon? RibbonAt(Point p) => IndexAt(p) is var i and >= 0 ? _flow.Ribbons[i] : null;

    /// <summary>The middle of a ribbon, where the pointer is surely over it.</summary>
    internal Point Middle(ToolkitRibbon r) => Build(Bounds.Width).Bands[_flow.Ribbons.ToList().IndexOf(r)].Shape.Bounds.Center;

    /// <summary>Keys: the arrows move from ribbon to ribbon, Enter or Space opens the list of the one in front, Escape lets go.</summary>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        var n = _flow.Ribbons.Count + _flow.Places.Count;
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
            Open(_hot, -1);
            e.Handled = true;
        }
    }

    /// <summary>The ribbon in front (by key or pointer; apps to kinds first, then kinds to levels), or -1: it comes to full color and its tip shows.</summary>
    internal void Focus(int index)
    {
        _hot = index;
        _hotKind = -1;
        ToolTip.SetTip(this, index < 0 ? null : TipOf(index, -1));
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
        _hotKind = -1;
        ToolTip.SetTip(this, null);
        Cursor = null;
        InvalidateVisual();
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        Open(_hot, _hotKind);
    }

    /// <summary>The colour keys of the kinds, in the order of <see cref="AppToolkit.Kinds"/>, by count: the largest kind takes chart colour 1, the next 2, and so on.</summary>
    internal static string[] KindKeys(AppToolkit flow) => W.RankKeys([.. flow.Kinds.Select(k => (double)k.Count)]);

    private IBrush Brush(string key) => this.TryFindResource(key, ActualThemeVariant, out var b) && b is IBrush brush ? brush : Brushes.Gray;

    private FormattedText Text(string s, string key, bool strong = false) =>
        new(s, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, W.Face(TextSize.Description, strong), W.Size(TextSize.Description), Brush(key));

}
