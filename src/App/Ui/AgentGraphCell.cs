// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace AiStackprint.Ui;

/// <summary>
/// The graph beside one step of a conversation, like a row of <c>git log --graph</c>: the main line, a line for every sub-agent that is running (a dot only in the
/// lane of the agent that made this step), and the curves where an agent branches off or rejoins. It fills the whole row, so the lines are unbroken from row to row.
/// </summary>
internal sealed class AgentGraphCell : Control
{
    private readonly GraphRow _row;
    private readonly string _kind;
    private readonly int _lanes;
    private readonly Func<Visual, double> _nodeY;   // where the step's dot sits: the middle of its first line, known once laid out
    private readonly Func<bool> _marked;   // the step is bookmarked

    public AgentGraphCell(GraphRow row, int lanes, string kind, string? tip, Func<Visual, double> nodeY, Func<bool> marked)
    {
        _marked = marked;
        _nodeY = nodeY;
        _row = row;
        _lanes = lanes;
        _kind = kind;
        IsHitTestVisible = tip != null;
        if (tip != null)
        {
            ToolTip.SetTip(this, tip);
        }
    }

    /// <summary>Width of the graph for this many lanes.</summary>
    public static double WidthFor(int lanes) => (lanes - 1) * Widths.GraphLane + 2 * Space.L;

    private static double X(int lane) => Space.L + lane * Widths.GraphLane;

    protected override Size MeasureOverride(Size availableSize) => new(WidthFor(_lanes), 0);

    private IBrush Brush(string key) => this.TryFindResource(key, ActualThemeVariant, out var b) && b is IBrush brush ? brush : Brushes.Gray;

    private static string AgentKey(int agent) => W.AgentKey(agent);

    public override void Render(DrawingContext context)
    {
        var h = Bounds.Height;
        var y = _nodeY(this);
        using (context.PushOpacity(BackgroundOpacity))
        {
            context.FillRectangle(Brush(W.SideKey), new Rect(Bounds.Size));   // the side menu's background, half see-through, so the steps' row lines show under it
        }

        context.DrawLine(new Pen(Brush(W.BorderKey), Stroke.Thin), new Point(Stroke.Thin / 2, 0), new Point(Stroke.Thin / 2, h));
        var main = new Pen(Brush(W.Muted), Stroke.Medium);
        context.DrawLine(main, new Point(X(0), 0), new Point(X(0), h));
        foreach (var b in _row.Open)
        {
            context.DrawLine(new Pen(Brush(AgentKey(b.Agent)), Stroke.Medium), new Point(X(b.Lane), 0), new Point(X(b.Lane), h));
        }

        foreach (var b in _row.Forks)
        {
            Branch(context, new Pen(Brush(AgentKey(b.Agent)), Stroke.Medium), new Point(X(0), y), X(b.Lane), h);   // leaves the main line, goes down
        }

        foreach (var b in _row.Joins)
        {
            Branch(context, new Pen(Brush(AgentKey(b.Agent)), Stroke.Medium), new Point(X(0), y), X(b.Lane), 0);   // comes back to the main line
        }

        var owner = _row.Owner;
        // few colors: gray for most steps, blue for you, red for an error, a sub-agent's own color on its branch; a bookmarked step has a ring in the accent
        var fill = _kind == "error" ? Brush(W.ErrorMark) : owner.Agent > 0 ? Brush(AgentKey(owner.Agent)) : Brush(_kind == "user" ? W.Accent : W.Muted);
        var r = _kind == "error" || owner.Agent == 0 && _kind == "user" ? Sizes.GraphNode + 1 : Sizes.GraphNode;   // you and errors: one larger; every other step the same
        var pos = new Point(X(owner.Lane), y);
        if (_marked())
        {
            context.DrawEllipse(null, new Pen(Brush(W.Accent), Stroke.Medium), pos, r + Stroke.Medium * 2, r + Stroke.Medium * 2);
        }

        context.DrawEllipse(fill, null, pos, r, r);
    }

    /// <summary>How much of the side menu's color shows behind the graph.</summary>
    internal const double BackgroundOpacity = 0.5;

    /// <summary>
    /// A branch between a dot on the main line and another lane, as git graphs draw it: it leaves the dot level, turns in a short bend and runs
    /// straight up or down the lane to the row's <paramref name="end"/>.
    /// </summary>
    private static void Branch(DrawingContext context, IPen pen, Point dot, double lane, double end)
    {
        var up = end < dot.Y ? -1 : 1;
        var bend = Math.Min(Sizes.GraphBend, Math.Abs(end - dot.Y));
        var turn = dot.Y + up * bend;
        var flat = Math.Min(lane - dot.X, 2 * Widths.GraphLane) * 0.6;   // a far lane: level for most of the way, then the bend
        var g = new StreamGeometry();
        using (var c = g.Open())
        {
            c.BeginFigure(dot, false);
            c.CubicBezierTo(new Point(lane - flat, dot.Y), new Point(lane, turn - up * bend * 0.8), new Point(lane, turn));
            c.LineTo(new Point(lane, end));
            c.EndFigure(false);
        }

        context.DrawGeometry(null, pen, g);
    }
}
