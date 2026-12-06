// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using Avalonia.Controls;

namespace AiStackprint.Ui;

/// <summary>A tint that stays: the text from a character offset to the end (such as the part of an instruction file past an app's limit).</summary>
internal sealed partial class CodeView
{
    private Marker? _mark;

    /// <summary>The character offset the tint starts at, or null when nothing is marked.</summary>
    internal int? MarkedFrom => _mark?.From;

    /// <summary>Tints the text from <paramref name="offset"/> (a character offset) to the end with the theme's <paramref name="brushKey"/>, until the view goes.</summary>
    public void Mark(int offset, string brushKey)
    {
        var tv = _editor.TextArea.TextView;
        if (_mark == null)
        {
            _mark = new Marker(this);
            tv.BackgroundRenderers.Add(_mark);
        }

        _mark.From = Math.Clamp(offset, 0, _editor.Document.TextLength);
        _mark.Key = brushKey;
        tv.InvalidateLayer(AvaloniaEdit.Rendering.KnownLayer.Background);
    }

    /// <summary>Draws the tint behind the marked text: from the offset to the end of its line, then whole lines (the brush follows the theme).</summary>
    private sealed class Marker(CodeView owner) : AvaloniaEdit.Rendering.IBackgroundRenderer
    {
        public int From;
        public string Key = W.ErrorTint;
        public AvaloniaEdit.Rendering.KnownLayer Layer => AvaloniaEdit.Rendering.KnownLayer.Background;

        public void Draw(AvaloniaEdit.Rendering.TextView textView, Avalonia.Media.DrawingContext drawingContext)
        {
            if (!textView.VisualLinesValid || !owner.TryFindResource(Key, owner.ActualThemeVariant, out var b) || b is not Avalonia.Media.IBrush brush)
            {
                return;
            }

            var doc = textView.Document;
            var segment = new AvaloniaEdit.Document.TextSegment { StartOffset = From, EndOffset = doc.TextLength };
            foreach (var r in AvaloniaEdit.Rendering.BackgroundGeometryBuilder.GetRectsForSegment(textView, segment, extendToFullWidthAtLineEnd: true))
            {
                drawingContext.FillRectangle(brush, r);
            }
        }
    }
}
