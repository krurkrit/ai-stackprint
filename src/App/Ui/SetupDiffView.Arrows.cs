// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

using Avalonia.Controls;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>The arrows that copy a change to the other side, and scrolling the two sides together.</summary>
internal sealed partial class SetupDiffView
{
    /// <summary>An arrow beside the first line of each change on this side: it copies that change to the other side (when that side can be typed in).</summary>
    private void Arrows(Pane from, Pane to)
    {
        from.Arrows.Children.Clear();
        from.Marks.Clear();
        if (from.View == null || !to.Editing)
        {
            return;
        }

        var toRight = from.Side == 0;
        foreach (var b in _side.Blocks)
        {
            var (line, count) = toRight ? (b.LeftLine, b.LeftCount) : (b.RightLine, b.RightCount);
            if (count == 0)
            {
                continue;
            }

            var block = b.Index;
            var button = IconBtn(toRight ? "arrow_right" : "arrow_left", toRight ? "Copy this change from the left to the right" : "Copy this change from the right to the left", () => CopyBlock(block, toRight), Accent);
            from.Marks.Add((button, line));
            from.Arrows.Children.Add(button);
        }

        PlaceArrows(from);
    }

    private static void PlaceArrows(Pane p)
    {
        foreach (var (button, line) in p.Marks)
        {
            var top = p.View?.LineTop(line);
            var visible = top is { } t && t > -p.View!.LineHeight && t < p.View.Bounds.Height;
            button.IsVisible = visible;
            if (visible)
            {
                Canvas.SetTop(button, top!.Value + ((p.View!.LineHeight - Math.Max(button.Bounds.Height, p.View.LineHeight)) / 2));
            }
        }
    }

    private void CopyBlock(int block, bool toRight)
    {
        Refresh();   // from what is typed now
        var target = _panes[toRight ? 1 : 0];
        if (target?.View == null || !target.Editing)
        {
            return;
        }

        var offset = target.View.VerticalOffset;
        _setting = true;
        target.View.Text = SetupSync.Apply(_rows, block, toRight);
        _setting = false;
        target.View.VerticalOffset = offset;
        Typed(target);
        Refresh();
    }

    private void Step(int by)
    {
        if (_aligned)
        {
            StepAligned(by);
            return;
        }

        var blocks = _side.Blocks;
        if (blocks.Count == 0)
        {
            return;
        }

        _at = _at < 0 ? (by > 0 ? 0 : blocks.Count - 1) : (_at + by + blocks.Count) % blocks.Count;
        var b = blocks[_at];
        _syncing = true;
        _panes[0]?.View?.ScrollToLine(b.LeftLine);
        _panes[1]?.View?.ScrollToLine(b.RightLine);
        _syncing = false;
        PlaceArrows(_panes[0]!);
        PlaceArrows(_panes[1]!);
    }

    /// <summary>One side scrolled: the other shows the lines at the same place in the diff, and the arrows follow their lines.</summary>
    private void Sync(Pane from)
    {
        PlaceArrows(from);
        if (_syncing || _panes[1 - from.Side] is not { View: { } other } to)
        {
            return;
        }

        var top = from.View!.LineAt(0);
        var map = from.Side == 0 ? _side.LeftToRight : _side.RightToLeft;
        if (top < 1 || top > map.Count)
        {
            return;
        }

        _syncing = true;
        other.ScrollLineToTop(map[top - 1]);
        _syncing = false;
        PlaceArrows(to);
    }
}
