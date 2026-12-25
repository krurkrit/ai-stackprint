// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace AiStackprint.Ui;

/// <summary>Keeps the buttons and file list in view while a long file scrolls the page: the column moves down with the scroll, never past the end of the content.</summary>
internal partial class ItemDetail
{
    private Control? _side;          // the Content tab's right column
    private ScrollViewer? _tree;     // the file list in it

    private ScrollViewer NewPage()
    {
        var page = new ScrollViewer();
        page.ScrollChanged += (_, _) => Pin();   // also when the content or the window changes size
        return page;
    }

    private void Pin()
    {
        if (_side?.Parent is not Control grid || grid.TranslatePoint(default, _scroll) is not { } top)
        {
            return;
        }

        if (_tree != null && _scroll.Viewport.Height > 0)
        {
            var above = _side.Bounds.Height - _tree.Bounds.Height;   // the buttons over the list
            _tree.MaxHeight = Math.Clamp(_scroll.Viewport.Height - above - (Space.XL * 2), Heights.ViewerS / 2, Heights.ViewerL);
        }

        var shift = Math.Clamp(Space.XL - top.Y, 0, Math.Max(0, grid.Bounds.Height - _side.Bounds.Height));
        _side.RenderTransform = new TranslateTransform(0, shift);
    }
}
