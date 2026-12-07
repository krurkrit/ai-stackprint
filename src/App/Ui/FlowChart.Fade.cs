// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using Avalonia;
using Avalonia.Media;
using Avalonia.Media.Immutable;

namespace AiStackprint.Ui;

/// <summary>
/// A ribbon's kind end: over the half of its width nearer its kind (<see cref="FadeSpan"/>) it rises to the kind's full color at the kind's bar,
/// so the color gathers at the kinds in the middle. The fade is one gradient fill with upright steps, eased in and out.
/// </summary>
internal sealed partial class FlowChart
{
    private const double FadeShare = 0.50, Solid = 0.10, DimEnd = 0.25;   // Solid: the share of a ribbon's width next to its kind in full color
    private const int Stops = 9;

    /// <summary>
    /// One ribbon: <paramref name="Shape"/> for the pointer; <paramref name="Drawn"/> runs on under the kind's bar so no seam shows there;
    /// the fade goes from <paramref name="FadeFrom"/> to <paramref name="FadeTo"/>, at one height; <paramref name="Leaving"/>: from a kind to a level.
    /// </summary>
    private sealed record Ribbon(Geometry Shape, Geometry Drawn, int Kind, Point FadeFrom, Point FadeTo, bool Leaving);

    /// <summary>
    /// Where a ribbon from <paramref name="x1"/> to <paramref name="x2"/> fades, at height <paramref name="y"/>: over the half nearer its kind, straight across
    /// (upright steps), so every ribbon meeting a kind changes color at the same place and they join smoothly whatever their slope.
    /// </summary>
    internal static (Point From, Point To) FadeSpan(double x1, double x2, double y, bool leaving)
    {
        var mid = (x1 + x2) / 2;
        return (new Point(mid, y), new Point(leaving ? x1 : x2, y));
    }

    /// <summary>
    /// Draws a ribbon in one fill: its body's strength up to where the fade starts, then rising to <paramref name="end"/> at the bar.
    /// <paramref name="shown"/> (0 to 1) is how much of the fade shows: while the ribbon sweeps in, its fade grows as its front nears the bar.
    /// </summary>
    private static void Paint(DrawingContext context, Ribbon r, IBrush brush, double body, double end, double shown)
    {
        if (end <= body || shown <= 0 || brush is not ISolidColorBrush solid)
        {
            context.DrawGeometry(Tint(brush, body), null, r.Drawn);
            return;
        }

        // The fade runs from FadeFrom to FadeTo (the kind); it reaches full color Solid of the length before the kind and holds it there
        var c = solid.Color;
        var full = 1 - Solid / FadeShare;
        var stops = new GradientStops();
        for (var i = 0; i < Stops; i++)
        {
            var f = (double)i / (Stops - 1);
            var strength = (body + (end - body) * f * f * (3 - 2 * f) * shown) * solid.Opacity;
            stops.Add(new GradientStop(Color.FromArgb((byte)Math.Round(255 * strength), c.R, c.G, c.B), f * full));
        }

        var b = r.Drawn.Bounds;
        RelativePoint In(Point p) => new((p.X - b.X) / b.Width, (p.Y - b.Y) / b.Height, RelativeUnit.Relative);
        context.DrawGeometry(new LinearGradientBrush { StartPoint = In(r.FadeFrom), EndPoint = In(r.FadeTo), GradientStops = stops }, null, r.Drawn);
    }

    /// <summary>
    /// How much of a ribbon's fade shows while it sweeps in: it grows as the front crosses the fade, from none to all. Into a kind that is up to
    /// <paramref name="end"/>, the ribbon's right edge; out of a kind, from the kind to where the fade ends.
    /// </summary>
    private static double FadeShown(Ribbon r, double front, double end)
    {
        var (from, to) = r.Leaving ? (r.FadeTo.X, r.FadeFrom.X) : (r.FadeFrom.X, end);
        var t = Math.Clamp((front - from) / Math.Max(to - from, 1), 0, 1);
        return t * t * (3 - 2 * t);
    }

    /// <summary>The brush's color at <paramref name="opacity"/>: no layer per ribbon, unlike pushing an opacity.</summary>
    private static IBrush Tint(IBrush brush, double opacity) =>
        brush is ISolidColorBrush s ? new ImmutableSolidColorBrush(s.Color, opacity * s.Opacity) : brush;
}
