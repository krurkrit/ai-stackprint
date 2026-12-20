// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

using AvaloniaEdit.Rendering;

namespace AiStackprint.Ui;

/// <summary>Agents sync's two editors: a tint behind each differing line, where a line is on screen, and the scroll position to keep the two side by side.</summary>
internal sealed partial class CodeView
{
    private LineBands? _bands;

    /// <summary>Tints whole lines behind the text: <paramref name="keys"/>[n - 1] is the theme brush key of line n (null: none). Follows the theme.</summary>
    public void Bands(IReadOnlyList<string?> keys)
    {
        var tv = _editor.TextArea.TextView;
        if (_bands == null)
        {
            _bands = new LineBands(this);
            tv.BackgroundRenderers.Add(_bands);
        }

        _bands.Keys = keys;
        tv.InvalidateLayer(KnownLayer.Background);
    }

    /// <summary>The top of 1-based <paramref name="line"/> in this view's own coordinates, or in those of <paramref name="relativeTo"/> (negative: scrolled above); null when it cannot be told yet.</summary>
    public double? LineTop(int line, Visual? relativeTo = null)
    {
        var tv = _editor.TextArea.TextView;
        var doc = _editor.Document;
        if (doc == null || line < 1 || line > doc.LineCount || !tv.IsArrangeValid)
        {
            return null;
        }

        var y = tv.GetVisualTopByDocumentLine(line) - tv.ScrollOffset.Y;
        return tv.TranslatePoint(new Point(0, y), relativeTo ?? this)?.Y;
    }

    /// <summary>The height of one line of text.</summary>
    public double LineHeight => _editor.TextArea.TextView.DefaultLineHeight;

    /// <summary>How far down the text is scrolled, in pixels.</summary>
    public double VerticalOffset
    {
        get => _editor.VerticalOffset;
        set => _editor.ScrollToVerticalOffset(value);
    }

    /// <summary>Puts the caret in the text and gives it the keyboard.</summary>
    public void FocusText() => _editor.TextArea.Focus();

    private sealed class LineBands(CodeView owner) : IBackgroundRenderer
    {
        public IReadOnlyList<string?> Keys = [];
        public KnownLayer Layer => KnownLayer.Background;

        public void Draw(TextView textView, DrawingContext drawingContext)
        {
            if (!textView.VisualLinesValid)
            {
                return;
            }

            foreach (var vl in textView.VisualLines)
            {
                var line = vl.FirstDocumentLine;
                if (line.LineNumber > Keys.Count || Keys[line.LineNumber - 1] is not { } key || !owner.TryFindResource(key, owner.ActualThemeVariant, out var b) || b is not IBrush brush)
                {
                    continue;
                }

                var top = vl.VisualTop - textView.ScrollOffset.Y;
                drawingContext.FillRectangle(brush, new Rect(0, top, textView.Bounds.Width, vl.Height));
            }
        }
    }
}
