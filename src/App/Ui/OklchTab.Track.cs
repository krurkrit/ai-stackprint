// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Media;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>A slider of the OKLCH tab.</summary>
internal sealed partial class OklchTab
{
    private const double BarHeight = 14, BarRound = BarHeight / 2, Handle = 8, HandleSize = 2 * Handle, Steps = 48, Stripe = 6;

    /// <summary>
    /// One slider: its colors (what it gives with the other two values as they are), stripes where a screen cannot show them, and a handle; a
    /// click or drag sets it. The colors are worked out when it is drawn, so a tab not shown costs nothing.
    /// </summary>
    private sealed class Track : Canvas
    {
        private readonly OklchTab _tab;
        private readonly int _k;
        private readonly Ellipse _outer = new Ellipse { Width = HandleSize, Height = HandleSize, StrokeThickness = Stroke.Indicator, IsHitTestVisible = false }.Themed(Shape.StrokeProperty, Surface);
        private readonly Ellipse _inner = new Ellipse { Width = HandleSize, Height = HandleSize, StrokeThickness = Stroke.Thin, IsHitTestVisible = false }.Themed(Shape.StrokeProperty, Text);
        private readonly Bar _bar;

        public Track(OklchTab tab, int k)
        {
            _tab = tab;
            _k = k;
            _bar = new Bar(tab, k) { Height = BarHeight, IsHitTestVisible = false };
            Height = HandleSize;
            Background = Brushes.Transparent;   // the whole height takes a press, not only the bar
            Canvas.SetTop(_bar, Handle - BarRound);
            Children.Add(_bar);
            Children.Add(_outer);
            Children.Add(_inner);
            PointerPressed += (_, e) =>
            {
                e.Pointer.Capture(this);
                Pick(e.GetPosition(this).X);
                e.Handled = true;
            };
            PointerMoved += (_, e) =>
            {
                if (e.Pointer.Captured == this)
                {
                    Pick(e.GetPosition(this).X);
                }
            };
            PointerReleased += (_, e) => e.Pointer.Capture(null);
            SizeChanged += (_, _) => Moved();
        }

        private void Pick(double x) => _tab.Set(_k, Math.Clamp(x / Math.Max(Bounds.Width, 1), 0, 1) * Max(_k));

        public void Moved()
        {
            var width = Bounds.Width;
            _bar.Width = width;
            _inner.Fill = new SolidColorBrush(_tab._view.Color);
            foreach (var e in new[] { _outer, _inner })
            {
                Canvas.SetLeft(e, _tab.Value(_k) / Max(_k) * width - Handle);
            }

            _bar.InvalidateVisual();
        }
    }

    /// <summary>The colors of one slider, and stripes over what a screen cannot show.</summary>
    private sealed class Bar(OklchTab tab, int k) : Control
    {
        public override void Render(DrawingContext context)
        {
            var width = Bounds.Width;
            if (width <= 0)
            {
                return;
            }

            var stops = new GradientStops();
            var shown = new bool[(int)Steps + 1];
            for (var i = 0; i <= Steps; i++)
            {
                var v = i / Steps * Max(k);
                double l = k == 0 ? v : tab._l, c = k == 1 ? v : tab._c, h = k == 2 ? v : tab._h;
                stops.Add(new GradientStop(Color.FromUInt32(Oklch.Fit(l, c, h)), i / Steps));
                shown[i] = Oklch.To(l, c, h) != null;
            }

            var bar = new RoundedRect(new Rect(0, 0, width, BarHeight), BarRound);
            context.DrawRectangle(new LinearGradientBrush
            {
                StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
                EndPoint = new RelativePoint(1, 0, RelativeUnit.Relative),
                GradientStops = stops
            }, null, bar);

            // each stripe a line in the card color beside one in the text color, so it shows on dark and light colors alike
            Pen? Line(string key) => this.TryFindResource(key, ActualThemeVariant, out var r) && r is IBrush b ? new Pen(b, Stroke.Thin) : null;
            var (pen, dark) = (Line(Surface), Line(Text));
            using (context.PushGeometryClip(new RectangleGeometry(new Rect(0, 0, width, BarHeight), BarRound, BarRound)))
            {
                for (var i = 0; i <= Steps && pen != null && dark != null; i++)
                {
                    if (shown[i])
                    {
                        continue;
                    }

                    var run = i;
                    while (run < Steps && !shown[run + 1])
                    {
                        run++;
                    }

                    // one striped part per run of steps a screen cannot show, from half a step before it to half a step after
                    double from = Math.Max(0, (i - .5) / Steps * width), to = Math.Min(width, (run + .5) / Steps * width);
                    using (context.PushClip(new Rect(from, 0, to - from, BarHeight)))
                    {
                        for (var x = from - BarHeight; x < to; x += Stripe)
                        {
                            context.DrawLine(pen, new Point(x, BarHeight), new Point(x + BarHeight, 0));
                            context.DrawLine(dark, new Point(x + Stroke.Thin, BarHeight), new Point(x + BarHeight + Stroke.Thin, 0));
                        }
                    }

                    i = run;
                }
            }

            if (this.TryFindResource(BorderKey, ActualThemeVariant, out var e) && e is IBrush edge)
            {
                context.DrawRectangle(null, new Pen(edge, Stroke.Thin), bar);   // the light end shows on a light card
            }
        }
    }
}
