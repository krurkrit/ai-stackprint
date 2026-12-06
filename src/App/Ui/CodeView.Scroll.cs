// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Ui;

/// <summary>Lines and scrolling: which line is where, and moving a line into view.</summary>
internal sealed partial class CodeView
{
    /// <summary>The log viewer lets the last line scroll up to the middle of the view (empty space below it), so the newest line is never hugging the bottom edge.</summary>
    public bool ScrollPastEnd
    {
        get => _editor.Options.AllowScrollBelowDocument;
        init => _editor.Options.AllowScrollBelowDocument = value;
    }

    /// <summary>The 1-based line in the middle of the view; 0 when nothing is shown.</summary>
    public int CenterLine() => LineAt(.5);

    /// <summary>The 1-based line at <paramref name="fraction"/> of the view's height (0 the top, 1 the bottom); 0 when nothing is shown.</summary>
    public int LineAt(double fraction)
    {
        var tv = _editor.TextArea.TextView;
        if (_editor.Document == null || !tv.VisualLinesValid)
        {
            return 0;
        }

        var line = tv.GetDocumentLineByVisualTop(tv.ScrollOffset.Y + tv.Bounds.Height * fraction);
        return line?.LineNumber ?? (fraction > 0 ? _editor.Document.LineCount : 0);
    }

    /// <summary>Lines in the text.</summary>
    public int LineCount => _editor.Document?.LineCount ?? 0;

    /// <summary>The view scrolled; the argument is how far down (negative: up).</summary>
    public event Action<double>? Scrolled
    {
        add
        {
            if (_scrolled == null)
            {
                _editor.TextArea.TextView.ScrollOffsetChanged += OnScroll;
            }

            _scrolled += value;
        }
        remove => _scrolled -= value;
    }

    private Action<double>? _scrolled;
    private double _lastOffset;

    private void OnScroll(object? sender, EventArgs e)
    {
        var y = _editor.TextArea.TextView.ScrollOffset.Y;
        var delta = y - _lastOffset;
        _lastOffset = y;
        _scrolled?.Invoke(delta);
    }

    /// <summary>Scrolls so line <paramref name="line"/> (1-based) is at the top of the view.</summary>
    public void ScrollLineToTop(int line)
    {
        var doc = _editor.Document;
        if (doc == null || doc.LineCount == 0)
        {
            return;
        }

        var tv = _editor.TextArea.TextView;
        tv.EnsureVisualLines();
        _editor.ScrollToVerticalOffset(tv.GetVisualTopByDocumentLine(Math.Clamp(line, 1, doc.LineCount)));
    }

    /// <summary>Scrolls to the last line with text; with <see cref="ScrollPastEnd"/> it ends up in the middle of the view.</summary>
    public void ScrollToEnd()
    {
        var doc = _editor.Document;
        if (doc == null || doc.LineCount == 0)
        {
            return;
        }

        var last = doc.LineCount;
        while (last > 1 && doc.GetLineByNumber(last).Length == 0)
        {
            last--;   // the empty line after the final newline
        }

        _editor.ScrollTo(last, 0);
    }

    /// <summary>Scrolls so a 1-based line shows, about the middle of the view, without selecting it.</summary>
    public void ScrollToLine(int line)
    {
        if (_editor.Document is { LineCount: > 0 } doc)
        {
            _editor.ScrollTo(Math.Clamp(line, 1, doc.LineCount), 0);
        }
    }

    /// <summary>Scrolls to a 1-based line (and sideways to <paramref name="column"/>, 0-based) and selects the whole line, as if picked to copy.</summary>
    public void Reveal(int line, int column)
    {
        var doc = _editor.Document;
        if (doc == null || doc.LineCount == 0)
        {
            return;
        }

        var l = doc.GetLineByNumber(Math.Clamp(line, 1, doc.LineCount));

        _editor.Select(l.Offset, l.Length);   // the whole line is selected, as if picked to copy (the column only decides how far it scrolls sideways)
        _editor.ScrollTo(l.LineNumber, column);
    }
}
