// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;

namespace AiStackprint.Ui;

/// <summary>
/// One line of text that runs to the left in a loop when it is too long for its place; it stands still while the pointer is over it. A text that fits only stands there.
/// Only a render transform moves, on the window's frames, and only while on screen.
/// </summary>
internal sealed class Marquee : Panel
{
    private const double Speed = 30;       // pixels a second: slow enough to read

    private readonly TextBlock _first, _second;
    private readonly TranslateTransform _move = new();
    private TimeSpan? _last;
    private bool _on, _over, _long, _asked;

    public Marquee(Func<TextBlock> text)
    {
        _first = text();
        _second = text();   // follows the first, so the loop has no empty stretch
        _first.RenderTransform = _move;
        _second.RenderTransform = _move;
        Children.Add(_first);
        Children.Add(_second);
        ClipToBounds = true;
        Background = Brushes.Transparent;   // the pointer is over it between the words too
    }

    /// <summary>How far the text has run.</summary>
    public double Offset => -_move.X;

    private double Lap => _first.DesiredSize.Width + Space.XXL;

    protected override Size MeasureOverride(Size availableSize)
    {
        _first.Measure(Size.Infinity);
        _second.Measure(Size.Infinity);
        return new Size(Math.Min(_first.DesiredSize.Width, availableSize.Width), _first.DesiredSize.Height);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var size = _first.DesiredSize;
        _long = size.Width > finalSize.Width + 0.5;   // half a pixel: rounding
        _second.Opacity = _long ? 1 : 0;
        if (!_long)
        {
            _move.X = 0;
            _last = null;
        }

        Ask();
        _first.Arrange(new Rect(0, 0, size.Width, finalSize.Height));
        _second.Arrange(new Rect(Lap, 0, size.Width, finalSize.Height));
        return finalSize;
    }

    protected override void OnPointerEntered(PointerEventArgs e)
    {
        base.OnPointerEntered(e);
        _over = true;
    }

    protected override void OnPointerExited(PointerEventArgs e)
    {
        base.OnPointerExited(e);
        _over = false;
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _on = true;
        _last = null;
        Ask();
    }

    /// <summary>The next frame, once, while the text has to run.</summary>
    private void Ask()
    {
        if (_on && _long && !_asked && TopLevel.GetTopLevel(this) is { } top)
        {
            _asked = true;
            top.RequestAnimationFrame(Frame);
        }
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        _on = false;
        base.OnDetachedFromVisualTree(e);
    }

    private void Frame(TimeSpan now)
    {
        _asked = false;
        if (!_on || !_long)
        {
            return;
        }

        if (_last is { } last && !_over)
        {
            _move.X = -((Offset + (now - last).TotalSeconds * Speed) % Lap);
        }

        _last = now;
        Ask();
    }
}
