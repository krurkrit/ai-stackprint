// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace AiStackprint.Ui;

/// <summary>A row's use over the period as small bars, the busiest day the tallest; a day without use is a thin line. Drawn, not built of controls: a list has many.</summary>
internal sealed class UseTrend : Control
{
    private const double Narrowest = Space.XS;   // a bar with its gap: with less room a bar stands for several days
    private readonly long[] _days;

    public UseTrend(long[] days)
    {
        _days = days;
        Height = Sizes.LogoS;
        ActualThemeVariantChanged += (_, _) => InvalidateVisual();
    }

    private IBrush Brush(string key) => this.TryFindResource(key, ActualThemeVariant, out var b) && b is IBrush brush ? brush : Brushes.Gray;

    public override void Render(DrawingContext context)
    {
        var step = Math.Max(1, (int)Math.Ceiling(_days.Length * Narrowest / Math.Max(1, Bounds.Width)));
        long[] bars = [.. _days.Chunk(step).Select(d => d.Sum())];
        double max = Math.Max(1, bars.Max());
        var each = Bounds.Width / bars.Length;
        var width = Math.Max(Stroke.Thin, each - Stroke.Thin);
        for (var i = 0; i < bars.Length; i++)
        {
            var h = bars[i] > 0 ? Math.Max(Stroke.Medium, Bounds.Height * bars[i] / max) : Stroke.Thin;
            context.FillRectangle(Brush(bars[i] > 0 ? W.Accent : W.BorderKey), new Rect(i * each, Bounds.Height - h, width, h));
        }
    }
}
