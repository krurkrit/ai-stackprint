// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;

namespace AiStackprint.Services;

/// <summary>A rectangle: a screen's work area or the widget, in pixels or device-independent units.</summary>
public readonly record struct Box(double X, double Y, double Width, double Height)
{
    public double Right => X + Width;
    public double Bottom => Y + Height;
    public double CenterX => X + Width / 2;
    public double CenterY => Y + Height / 2;
}

/// <summary>
/// Keeps the usage widget where it was left when the screen changes. On each axis it is anchored to the side it is nearer, or to the middle
/// when its own middle is within <see cref="CenterBandX"/> (<see cref="CenterBandY"/> up and down) of the work area's; the gap is measured from
/// the widget's edge on that side, so a widget that grows or shrinks stays against it. Put back, it is always wholly inside the work area.
/// </summary>
public static class WidgetPlacement
{
    /// <summary>How near the middle counts as the middle, in device-independent units.</summary>
    public const double CenterBandX = 100, CenterBandY = 75;

    private const string Start = "Start", Center = "Center", End = "End";

    /// <summary>The place of <paramref name="widget"/> on <paramref name="area"/> (both in device-independent units); the screen fields are left to the caller.</summary>
    public static WidgetPlace Save(Box widget, Box area)
    {
        var (ax, ox) = Axis(widget.X, widget.Width, area.X, area.Width, CenterBandX);
        var (ay, oy) = Axis(widget.Y, widget.Height, area.Y, area.Height, CenterBandY);
        return new WidgetPlace { AnchorX = ax, OffsetX = ox, AnchorY = ay, OffsetY = oy };
    }

    /// <summary>The widget's top-left corner for <paramref name="p"/> on <paramref name="area"/>, at its current size (device-independent units).</summary>
    public static (double X, double Y) Restore(WidgetPlace p, double width, double height, Box area) =>
        (Back(p.AnchorX, p.OffsetX, width, area.X, area.Width), Back(p.AnchorY, p.OffsetY, height, area.Y, area.Height));

    /// <summary>
    /// The screen to put it back on (an index into <paramref name="screens"/>, work areas in pixels): the one with the saved work area, else the one
    /// holding its middle, else the one whose middle is nearest; -1 when there is none.
    /// </summary>
    public static int Screen(IReadOnlyList<Box> screens, Box saved)
    {
        if (screens.Count == 0)
        {
            return -1;
        }

        for (var i = 0; i < screens.Count; i++)
        {
            if (screens[i] == saved)
            {
                return i;
            }
        }

        for (var i = 0; i < screens.Count; i++)
        {
            var s = screens[i];
            if (saved.CenterX >= s.X && saved.CenterX < s.Right && saved.CenterY >= s.Y && saved.CenterY < s.Bottom)
            {
                return i;
            }
        }

        var best = 0;
        for (var i = 1; i < screens.Count; i++)
        {
            if (Distance(screens[i], saved) < Distance(screens[best], saved))
            {
                best = i;
            }
        }

        return best;
    }

    private static double Distance(Box a, Box b) => Math.Pow(a.CenterX - b.CenterX, 2) + Math.Pow(a.CenterY - b.CenterY, 2);

    private static (string Anchor, double Offset) Axis(double start, double size, double areaStart, double areaSize, double band)
    {
        var mid = start + size / 2;
        var areaMid = areaStart + areaSize / 2;
        if (Math.Abs(mid - areaMid) <= band)
        {
            return (Center, mid - areaMid);
        }

        var before = start - areaStart;
        var after = areaStart + areaSize - (start + size);
        return before <= after ? (Start, before) : (End, after);
    }

    private static double Back(string anchor, double offset, double size, double areaStart, double areaSize)
    {
        var at = anchor switch
        {
            Start => areaStart + offset,
            Center => areaStart + areaSize / 2 + offset - size / 2,
            _ => areaStart + areaSize - offset - size
        };
        return Math.Clamp(at, areaStart, Math.Max(areaStart, areaStart + areaSize - size));
    }
}
