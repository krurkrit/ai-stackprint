// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace AiStackprint.Ui;

/// <summary>
/// The band in the middle gutter of the side-by-side diff that joins a change on the left to the same change on the right: it leaves the left block's edge,
/// curves across and arrives at the right block's edge, so a side with fewer lines (or only a thin line) narrows to a wedge. It follows the two blocks' heights.
/// </summary>
internal sealed class DiffConnector : Avalonia.Controls.Shapes.Path
{
    private readonly Control _left, _right;
    private (double L, double R, double W) _last;

    public DiffConnector(Control left, Control right, string brushKey)
    {
        _left = left;
        _right = right;
        IsHitTestVisible = false;
        Width = Sizes.DiffGutter - Ui.Stroke.Thin;   // after the gutter's edge line
        HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Left;
        VerticalAlignment = Avalonia.Layout.VerticalAlignment.Top;
        this.Themed(FillProperty, brushKey);
        LayoutUpdated += (_, _) => Rebuild();
    }

    private void Rebuild()
    {
        var now = (_left.Bounds.Height, _right.Bounds.Height, Width);
        if (now == _last || now.Width <= 0)
        {
            return;
        }

        _last = now;
        var (hl, hr, w) = now;
        var geometry = new StreamGeometry();
        using (var ctx = geometry.Open())
        {
            ctx.BeginFigure(new Point(0, 0), true);
            ctx.CubicBezierTo(new Point(w / 2, 0), new Point(w / 2, 0), new Point(w, 0));
            ctx.LineTo(new Point(w, hr));
            ctx.CubicBezierTo(new Point(w / 2, hr), new Point(w / 2, hl), new Point(0, hl));
            ctx.EndFigure(true);
        }

        Data = geometry;
    }
}
