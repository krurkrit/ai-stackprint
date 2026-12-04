// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using Avalonia;
using Avalonia.Controls;

namespace AiStackprint.Ui;

/// <summary>The tint that marks lines and fades out.</summary>
internal sealed partial class CodeView
{
    private Flasher? _flash;
    private Avalonia.Threading.DispatcherTimer? _flashTimer;

    /// <summary>Tints lines from <paramref name="fromLine"/> (1-based) to the end and fades the tint out over <paramref name="seconds"/>.</summary>
    public void Flash(int fromLine, double seconds) => Flash(fromLine, int.MaxValue, seconds);

    /// <summary>Tints lines <paramref name="fromLine"/> to <paramref name="toLine"/> (1-based) and fades the tint out over <paramref name="seconds"/>.</summary>
    public void Flash(int fromLine, int toLine, double seconds)
    {
        if (seconds <= 0 || _disposed)
        {
            return;
        }

        var tv = _editor.TextArea.TextView;
        if (_flash == null)
        {
            _flash = new Flasher();
            tv.BackgroundRenderers.Add(_flash);
        }
        _flash.From = Math.Max(1, fromLine);
        _flash.To = toLine;
        _flash.Start = DateTime.UtcNow;
        _flash.Seconds = seconds;
        _flash.Brush = this.TryFindResource(W.HighlightKey, ActualThemeVariant, out var b) ? b as Avalonia.Media.IBrush : null;
        _flashTimer ??= new Avalonia.Threading.DispatcherTimer(TimeSpan.FromMilliseconds(60), Avalonia.Threading.DispatcherPriority.Render, (_, _) =>
        {
            tv.InvalidateLayer(AvaloniaEdit.Rendering.KnownLayer.Background);
            if (_disposed || _flash.Done)
            {
                _flashTimer!.Stop();
            }
        });
        _flashTimer.Start();
    }

    /// <summary>Draws the fading tint behind the flashed lines.</summary>
    private sealed class Flasher : AvaloniaEdit.Rendering.IBackgroundRenderer
    {
        public int From, To = int.MaxValue;
        public DateTime Start;
        public double Seconds;
        public Avalonia.Media.IBrush? Brush;
        private double Progress => (DateTime.UtcNow - Start).TotalSeconds / Seconds;
        public bool Done => Seconds <= 0 || Progress >= 1;
        public AvaloniaEdit.Rendering.KnownLayer Layer => AvaloniaEdit.Rendering.KnownLayer.Background;

        public void Draw(AvaloniaEdit.Rendering.TextView textView, Avalonia.Media.DrawingContext drawingContext)
        {
            if (Brush == null || Done || !textView.VisualLinesValid)
            {
                return;
            }

            using (drawingContext.PushOpacity(Math.Clamp(1 - Progress, 0, 1)))
            {
                foreach (var vl in textView.VisualLines)
                {
                    if (vl.FirstDocumentLine.LineNumber >= From && vl.FirstDocumentLine.LineNumber <= To)
                    {
                        drawingContext.FillRectangle(Brush, new Rect(0, vl.VisualTop - textView.ScrollOffset.Y, textView.Bounds.Width, vl.Height));
                    }
                }
            }
        }
    }

    public string Text { get => _editor.Text; set => _editor.Text = value; }
    public bool ReadOnly { get => _editor.IsReadOnly; set => _editor.IsReadOnly = value; }
    public event EventHandler? Changed { add => _editor.TextChanged += value; remove => _editor.TextChanged -= value; }
}
