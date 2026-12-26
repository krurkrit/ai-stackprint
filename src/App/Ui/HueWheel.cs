// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using AiStackprint.Services;

using Avalonia;
using Avalonia.Collections;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Layout;
using Avalonia.Media;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>
/// The OKLCH hue wheel of Appearance › Chart colors: a ring of every hue (at one lightness and chroma), 0° at the top and turning clockwise,
/// and each chart slot as a numbered dot at its own hue with a line from the middle (every line alike); slot 1, the color the generated ones start from, has a
/// ring round it. Generated colors in later rounds sit further in (a ramp's, which share a hue, step inward one by one as small dots, every second one to the other side of the ray, so none covers another), and a round of a
/// phase-shifted loop or hue step is joined up, so the rounds' shapes show. Each dot is a button: <c>details</c> makes what its pop-up shows
/// (the slot's code; "Add to palette" for one past it).
/// </summary>
internal static class HueWheel
{
    private const double Box = 236, Outer = 92, Inner = 68, RingLightness = .68, RingChroma = .14, LabelGap = 14, LabelBox = 32,
        Dot = 8, SmallDot = 4, FirstDot = 10, FirstRing = 3, Center = 3, RoundOut = 8, RoundIn = 22, Fan = 5, Dash = 3, Gap = 2, Faint = .25, Strong = .6;
    private const double CenterSize = 2 * Center, RingSize = 2 * (FirstDot + FirstRing);

    // A ramp's generated dots: from just inside slot 1's ring to just outside the center dot, never on slot 1
    private const double RampFrom = (Outer + Inner) / 2 + RoundOut - FirstDot - FirstRing - SmallDot - Gap, RampTo = Center + SmallDot + Fan;
    private const int Segments = 72, Tries = 12;
    private const double Inward = 4;   // the step a covering dot moves in by
    private const double MarkOut = 3;  // the picked slot's ring: this far outside the dot (outside slot 1's ring)

    /// <summary>How wide and high the wheel is, its hue labels included.</summary>
    internal const double Size = Box;

    /// <param name="details">
    /// For slot index i (0-based) and its color, the pop-up's content. Null: the dots are
    /// only shown (a picker's preview).
    /// </param>
    /// <param name="mark">The slot (0-based) being picked, ringed in the accent color; -1 for none.</param>
    public static Control Build(IReadOnlyList<Color> colors, int palette, ChartColors g, Func<int, Color, Control>? details, int mark = -1)
    {
        var canvas = new Canvas { Width = Box, Height = Box };
        canvas.Children.Add(new Ring { Width = Box, Height = Box, IsHitTestVisible = false });
        foreach (var deg in new[] { 0, 90, 180, 270 })
        {
            canvas.Children.Add(At(new Border
            {
                Width = LabelBox,
                Height = LabelBox,
                Child = Txt($"{deg}°", TextSize.ChartLabel, false, Muted).With(t =>
                {
                    t.HorizontalAlignment = HorizontalAlignment.Center;
                    t.VerticalAlignment = VerticalAlignment.Center;
                })
            }, Polar(deg, Outer + LabelGap), LabelBox / 2));
        }

        canvas.Children.Add(At(new Ellipse { Width = CenterSize, Height = CenterSize, Opacity = Strong }.Themed(Shape.FillProperty, Muted), new Point(Box / 2, Box / 2), Center));

        var rounds = Enumerable.Range(0, colors.Count).Select(i => i < palette ? 0 : PaletteGenerator.Round(i, g)).ToArray();
        var last = Math.Max(rounds.DefaultIfEmpty(0).Max(), 1);
        Point Place(int i)
        {
            var h = Oklch.From(colors[i].ToUInt32()).H;
            if (g.Mode == ChartColors.Ramp)
            {
                if (i < palette)
                {
                    return Polar(h, (Outer + Inner) / 2 + RoundOut);
                }

                // a ramp's colors share one hue: each a step further in, every second one to the other side of the ray, so none covers another
                var k = i - palette;
                var radius = RampFrom - (RampFrom - RampTo) * k / Math.Max(colors.Count - palette - 1, 1);
                var p = Polar(h, radius);
                var side = k % 2 == 0 ? Fan : -Fan;
                var rad = h * Math.PI / 180;
                return new Point(p.X + side * Math.Cos(rad), p.Y + side * Math.Sin(rad));
            }

            var offset = rounds.Any(r => r > 0) ? RoundOut - RoundIn * rounds[i] / last : 0;
            return Polar(h, (Outer + Inner) / 2 + offset);
        }

        var points = Enumerable.Range(0, colors.Count).Select(Place).ToArray();
        double Size(int i) => i == 0 ? FirstDot + FirstRing : g.Mode == ChartColors.Ramp && i >= palette ? SmallDot : Dot;
        Apart(points, Size);
        if (g.Mode is ChartColors.PhaseLoop or ChartColors.HueStep)
        {
            foreach (var round in Enumerable.Range(0, colors.Count).Where(i => i >= palette || i == 0).GroupBy(i => rounds[i]).Where(r => r.Count() >= 3))
            {
                canvas.Children.Add(new Polygon
                {
                    Points = [.. round.Select(i => points[i])],
                    StrokeThickness = Stroke.Thin,
                    Opacity = round.Key == 0 ? Strong : Faint,
                    StrokeDashArray = round.Key == 0 ? null : new AvaloniaList<double> { Dash, Dash },
                    IsHitTestVisible = false
                }.Themed(Shape.StrokeProperty, Text));
            }
        }

        for (var i = 0; i < colors.Count; i++)
        {
            canvas.Children.Add(new Line
            {
                StartPoint = new Point(Box / 2, Box / 2),
                EndPoint = points[i],
                StrokeThickness = Stroke.Thin,
                Opacity = Faint,
                StrokeDashArray = [Dash, Gap],   // every slot's line alike: slot 1 is marked by its ring only
                IsHitTestVisible = false
            }.Themed(Shape.StrokeProperty, Text));
        }

        // The dots on top, slot 1 last so it is never covered
        foreach (var i in Enumerable.Range(1, Math.Max(colors.Count - 1, 0)).Append(0).Where(i => i < colors.Count))
        {
            var small = g.Mode == ChartColors.Ramp && i >= palette;   // a ramp's colors share a hue: small, unnumbered dots that do not cover each other (the tooltip has the slot)
            var r = i == 0 ? FirstDot : small ? SmallDot : Dot;
            var size = 2 * r;
            if (i == 0)
            {
                canvas.Children.Add(At(new Ellipse { Width = RingSize, Height = RingSize, StrokeThickness = Stroke.Medium, Opacity = Strong, IsHitTestVisible = false }
                    .Themed(Shape.StrokeProperty, Text), points[i], r + FirstRing));
            }

            if (i == mark)
            {
                var around = r + FirstRing + MarkOut;
                var across = 2 * around;
                canvas.Children.Add(At(new Ellipse { Width = across, Height = across, StrokeThickness = Stroke.Medium, IsHitTestVisible = false }
                    .Themed(Shape.StrokeProperty, Accent), points[i], around));
            }

            var c = colors[i];
            var tip = T.Get(i < palette ? "chartColors.slot" : "chartColors.slot.generated", ("number", i + 1), ("color", $"#{c.R:X2}{c.G:X2}{c.B:X2}"));
            var dot = new Grid
            {
                Width = size,
                Height = size,
                Children = { new Ellipse { StrokeThickness = small ? Stroke.Thin : Stroke.Medium, Fill = new SolidColorBrush(c) }.Themed(Shape.StrokeProperty, Surface) }
            };
            if (!small)
            {
                dot.Children.Add(new TextBlock
                {
                    Text = $"{i + 1}",
                    FontSize = W.Size(TextSize.ChartLabel),
                    FontWeight = W.Emphasis,   // a number in a dot: bold, in the Fine print family
                    Foreground = new SolidColorBrush(BestText(c, Theme.AccentTexts.Light, Theme.AccentTexts.Dark)),
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                });
            }

            if (details == null)
            {
                ToolTip.SetTip(dot, tip);
                canvas.Children.Add(At(dot, points[i], r));
                continue;
            }

            var button = new Button
            {
                Width = size,
                Height = size,
                MinWidth = 0,
                MinHeight = 0,
                Padding = new Thickness(0),
                BorderThickness = new Thickness(0),
                CornerRadius = new CornerRadius(r),
                Background = Brushes.Transparent,
                Content = dot,
                Flyout = new Flyout { Content = details(i, c) }
            }.KeepFill();   // the dot itself, no button fill on hover
            ToolTip.SetTip(button, tip);
            canvas.Children.Add(At(button, points[i], r));
        }

        return canvas;
    }

    /// <summary>
    /// Moves a dot that would cover one placed before it (a generated color at about a palette color's hue) inward along its ray until it is clear,
    /// so every dot can be pointed at and clicked; <paramref name="size"/> gives each dot's radius.
    /// </summary>
    private static void Apart(Point[] points, Func<int, double> size)
    {
        var middle = new Point(Box / 2, Box / 2);
        for (var i = 1; i < points.Length; i++)
        {
            for (var step = 0; step < Tries && Enumerable.Range(0, i).Any(j => Distance(points[i], points[j]) < size(i) + size(j) + Gap); step++)
            {
                var v = points[i] - middle;
                var length = Math.Sqrt(v.X * v.X + v.Y * v.Y);
                if (length <= Inward + Center)
                {
                    break;
                }

                points[i] = middle + v * ((length - Inward) / length);
            }
        }
    }

    private static double Distance(Point a, Point b) => Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Y - b.Y) * (a.Y - b.Y));

    /// <summary>Where hue <paramref name="degrees"/> is at <paramref name="radius"/> from the middle: 0° up, turning clockwise.</summary>
    private static Point Polar(double degrees, double radius)
    {
        var a = (degrees - 90) * Math.PI / 180;
        return new Point(Box / 2 + radius * Math.Cos(a), Box / 2 + radius * Math.Sin(a));
    }

    /// <summary><paramref name="c"/> centered on <paramref name="p"/> (<paramref name="half"/> is half its size).</summary>
    private static T At<T>(T c, Point p, double half) where T : Control
    {
        Canvas.SetLeft(c, p.X - half);
        Canvas.SetTop(c, p.Y - half);
        return c;
    }

    /// <summary>The ring of hues, drawn once per frame from shapes and colors made once.</summary>
    private sealed class Ring : Control
    {
        private static readonly (Geometry Shape, IBrush Fill)[] _segments = [.. Enumerable.Range(0, Segments).Select(Segment)];

        public override void Render(DrawingContext context)
        {
            foreach (var (shape, fill) in _segments)
            {
                context.DrawGeometry(fill, null, shape);
            }
        }

        private static (Geometry, IBrush) Segment(int s)
        {
            double a1 = s * 360.0 / Segments, a2 = (s + 1) * 360.0 / Segments + .6;   // a little overlap, so no seams show
            var geo = new StreamGeometry();
            using (var c = geo.Open())
            {
                c.BeginFigure(Polar(a1, Outer), true);
                c.ArcTo(Polar(a2, Outer), new Size(Outer, Outer), 0, false, SweepDirection.Clockwise);
                c.LineTo(Polar(a2, Inner));
                c.ArcTo(Polar(a1, Inner), new Size(Inner, Inner), 0, false, SweepDirection.CounterClockwise);
                c.EndFigure(true);
            }

            return (geo, new Avalonia.Media.Immutable.ImmutableSolidColorBrush(Color.FromUInt32(Oklch.Fit(RingLightness, RingChroma, a1))));
        }
    }
}
