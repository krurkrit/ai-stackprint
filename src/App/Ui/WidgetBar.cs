// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace AiStackprint.Ui;

/// <summary>A widget bar: the track, the used part in the accent, and a thin mark where an even pace would be now.</summary>
internal sealed class WidgetBar(double used, double? pace) : Control
{
    public double Used { get; } = used;
    public double? Pace { get; } = pace;

    protected override Size MeasureOverride(Size availableSize) => new(0, Sizes.BarWidget + 2 * Sizes.PaceMarkRise);

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        ActualThemeVariantChanged += (_, _) => InvalidateVisual();
    }

    public override void Render(DrawingContext context)
    {
        double w = Bounds.Width, top = Sizes.PaceMarkRise, h = Sizes.BarWidget, r = h / 2;
        context.DrawRectangle(Brush(W.Subtle), null, new Rect(0, top, w, h), r, r);
        var fill = w * Math.Clamp(Used, 0, 100) / 100;
        if (fill > 0)
        {
            context.DrawRectangle(Brush(W.Accent), null, new Rect(0, top, Math.Max(fill, h), h), r, r);
        }

        if (Pace is { } p)
        {
            var x = Math.Clamp(w * p / 100, Sizes.PaceMark / 2, w - Sizes.PaceMark / 2);
            using (context.PushOpacity(PaceMarkOpacity))
            {
                context.DrawRectangle(Brush(W.Text), null, new Rect(x - Sizes.PaceMark / 2, 0, Sizes.PaceMark, Bounds.Height), Sizes.PaceMark / 2, Sizes.PaceMark / 2);
            }
        }
    }

    /// <summary>The pace mark is the text color, faded so it reads as a guide over the bar.</summary>
    public const double PaceMarkOpacity = 0.55;

    private IBrush Brush(string key) => this.TryFindResource(key, ActualThemeVariant, out var v) && v is IBrush b ? b : Brushes.Gray;
}
