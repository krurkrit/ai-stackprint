// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>
/// The comparison page's first view: the two texts lined up row by row, read-only. A line number column in front of each side, a middle gutter with arrows
/// that put a change in the other side's text (not written until Save changes), and a thin colored line where a side has no lines. Each side has Edit.
/// </summary>
internal sealed partial class SetupDiffView
{
    private const int Context = 3;   // unchanged lines kept around a change
    private readonly List<Control> _blocks = [];
    private bool _all, _aligned;   // show every unchanged line; the aligned view (not the editors) is showing
    private ContentControl _diffHost = new();

    /// <summary>True when the texts can be lined up: nothing is being typed, no side is a placeholder, and both are short enough to compare.</summary>
    private bool UseAligned() => _panes is [{ } a, { } b] && !a.Editing && !b.Editing && a.Placeholder == null && b.Placeholder == null && SideDiff.Comparable(Current(a), Current(b));

    private StackPanel AlignedView()
    {
        _aligned = true;
        var (left, right) = (_panes[0]!, _panes[1]!);
        _rows = SetupDiff.Aligned(SetupDiff.Clean(Current(left)), SetupDiff.Clean(Current(right)));
        _blocks.Clear();
        var count = _rows.Where(o => o.Block >= 0).Select(o => o.Block).Distinct().Count();
        _count.Text = Differences(count);
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions($"{Sizes.DiffNumber},*,{Sizes.DiffGutter},{Sizes.DiffNumber},*") };
        grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
        Put(grid, 0, 0, Head(left).With(h => Grid.SetColumnSpan(h, 2)));
        Put(grid, 0, 3, Head(right).With(h => Grid.SetColumnSpan(h, 2)));
        var show = Visible(_rows);
        int last = -1, at = 1;
        for (var n = 0; n < show.Count; n++)
        {
            var i = show[n];
            if (last >= 0 && i > last + 1)
            {
                Gap(grid, at++, i - last - 1);
            }

            var end = i;
            if (_rows[i].Block >= 0)
            {
                while (end + 1 < _rows.Count && _rows[end + 1].Block == _rows[i].Block)
                {
                    end++;
                }

                Block(grid, at++, [.. _rows.Skip(i).Take(end - i + 1)]);
                n += end - i;
            }
            else
            {
                Plain(grid, at++, _rows[i]);
            }

            last = end;
        }

        if (last >= 0 && last < _rows.Count - 1)
        {
            Gap(grid, at, _rows.Count - 1 - last);
        }

        var panel = new StackPanel { Spacing = Space.M };
        if (_panes.Any(p => p != null && Edited(p)))
        {
            panel.Children.Add(SaveBar());
        }

        panel.Children.Add(Card(grid));
        return panel;
    }

    private bool Edited(Pane p) => p.App != null && _edits.Keys.Any(k => k.App == p.App);

    /// <summary>A side's title, whether it has typed text, and Edit.</summary>
    private Control Head(Pane p)
    {
        var bar = new DockPanel { Margin = new Thickness(Space.M, Space.S) };
        if (p.Editable)
        {
            var edit = Btn(T.Get("sync.edit"), () => StartEdit(p), false, "edit").With(b => b.MinHeight = Sizes.CompactControl);
            DockPanel.SetDock(edit, Dock.Right);
            bar.Children.Add(edit);
            if (Edited(p) && AppsMenu(p) is { } saveTo)
            {
                DockPanel.SetDock(saveTo, Dock.Right);
                bar.Children.Add(saveTo);   // typed by an arrow: which of the apps holding this copy it is saved to
            }
        }

        bar.Children.Add(Row(Title(p), Edited(p) ? Txt(T.Get("sync.edited"), TextSize.Description, false, WarningKey) : (Control)new Border()).With(r => r.VerticalAlignment = VerticalAlignment.Center));
        return bar;
    }

    private static string Differences(int count) => count == 0 ? T.Get("sync.noDifferences") : T.Get("sync.differences", ("count", count));

    private Control SaveBar()
    {
        var sides = _panes.Where(p => p != null && Edited(p)).Select(p => p!.Side).ToList();
        var changed = sides.Count > 1 ? T.Get("sync.unsaved.both") : sides.Contains(0) ? T.Get("sync.unsaved.left") : T.Get("sync.unsaved.right");
        return Card(Row(Txt(changed, TextSize.Badge, true), Btn(T.Get("sync.saveChanges"), () => Fire.Forget(SaveAsync([.. _panes.Where(p => p != null && Edited(p))!])), true),
            Btn(T.Get("sync.discard"), () =>
            {
                _edits.Clear();
                Relayout();
            })));
    }

    /// <summary>The rows shown: all, or the changed ones with a few lines around them.</summary>
    private List<int> Visible(IReadOnlyList<DiffRow> rows)
    {
        var shown = new List<int>();
        for (var i = 0; i < rows.Count; i++)
        {
            if (_all || rows.Skip(Math.Max(0, i - Context)).Take((2 * Context) + 1).Any(o => o.Kind != DiffKind.Same))
            {
                shown.Add(i);
            }
        }

        return shown;
    }

    private static void Gap(Grid grid, int row, int count)
    {
        grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
        var note = Txt(T.Get("sync.unchangedLines", ("count", count)), TextSize.Description, false, Muted).With(t => t.HorizontalAlignment = HorizontalAlignment.Center);
        var cell = new Border { Padding = new Thickness(0, Space.XS), Child = note }.Themed(Border.BackgroundProperty, Subtle);
        Grid.SetRow(cell, row);
        Grid.SetColumnSpan(cell, 5);
        grid.Children.Add(cell);
    }

    private static void Put(Grid grid, int row, int col, Control c)
    {
        Grid.SetRow(c, row);
        Grid.SetColumn(c, col);
        grid.Children.Add(c);
    }

    /// <summary>A line number column: a line after the numbers, between them and the text.</summary>
    private static Border NumCell(Control child, string? brush) => Cell(child, brush).With(b => b.BorderThickness = Sizes.DiffEdgeAfter).Themed(Border.BorderBrushProperty, BorderKey);

    /// <summary>The middle gutter: a line before it, between the left text and the arrows.</summary>
    private static Border Edged(Control? inner) => new Border { BorderThickness = Sizes.DiffEdgeBefore, Child = inner }.Themed(Border.BorderBrushProperty, BorderKey);

    private static Control Line(string text) => Mono(text.Length == 0 ? " " : text).With(t => t.TextWrapping = TextWrapping.NoWrap);

    private static Control Num(int? n) => Txt(n?.ToString() ?? "", TextSize.Description, false, Muted).With(t => t.HorizontalAlignment = HorizontalAlignment.Right);

    private static Border Cell(Control? child, string? brush = null)
    {
        var b = new Border { Padding = new Thickness(Space.M, 0), Child = child, ClipToBounds = true };
        return brush == null ? b : b.Themed(Border.BackgroundProperty, brush);
    }

    private static void Plain(Grid grid, int row, DiffRow d)
    {
        grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
        Put(grid, row, 0, NumCell(Num(d.Number), null));
        Put(grid, row, 1, Cell(Line(d.Left ?? "")));
        Put(grid, row, 2, Edged(null));
        Put(grid, row, 3, NumCell(Num(d.RightNumber), null));
        Put(grid, row, 4, Cell(Line(d.Right ?? "")));
    }

    /// <summary>
    /// One change: its lines on each side in a column. A side with no lines (the other side added or removed them) shows only a thin colored line where they
    /// would go, and the side that has them is wrapped in the color.
    /// </summary>
    private void Block(Grid grid, int row, IReadOnlyList<DiffRow> rows)
    {
        grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
        var left = rows.Where(o => o.Left != null).ToList();
        var right = rows.Where(o => o.Right != null).ToList();
        var key = left.Count == 0 ? DiffAdded : right.Count == 0 ? DiffRemoved : DiffChanged;
        Control Strip() => new Border { Height = Sizes.DiffStrip, VerticalAlignment = VerticalAlignment.Top }.Themed(Border.BackgroundProperty, key);
        Control Side(IEnumerable<Control> lines, int col, bool empty)
        {
            var cell = empty ? Strip() : Cell(new StackPanel().With(p => p.Children.AddRange(lines)), key);
            cell.VerticalAlignment = VerticalAlignment.Top;
            Put(grid, row, col, cell);
            return cell;
        }

        var leftSide = Side(left.Select(o => Line(o.Left!)), 1, left.Count == 0);
        Put(grid, row, 0, left.Count == 0 ? Strip() : NumCell(new StackPanel().With(p => p.Children.AddRange(left.Select(o => Num(o.Number)))), key).With(b => b.VerticalAlignment = VerticalAlignment.Top));
        Put(grid, row, 3, right.Count == 0 ? Strip() : NumCell(new StackPanel().With(p => p.Children.AddRange(right.Select(o => Num(o.RightNumber)))), key).With(b => b.VerticalAlignment = VerticalAlignment.Top));
        var rightSide = Side(right.Select(o => Line(o.Right!)), 4, right.Count == 0);
        var gutter = new Grid { Children = { new DiffConnector(leftSide, rightSide, key) } };
        gutter.Children.Add(BlockArrows(rows[0].Block));
        Put(grid, row, 2, Edged(gutter));
        _blocks.Add(gutter);
    }

    /// <summary>The two arrows of a change: put the left side's lines in the right text (arrow right), or the right side's in the left text (arrow left); only into a side that can be edited.</summary>
    private Grid BlockArrows(int block)
    {
        var arrows = new Grid { VerticalAlignment = VerticalAlignment.Top };
        if (_panes[1]?.Editable == true)
        {
            arrows.Children.Add(IconBtn("arrow_right", T.Get("sync.toRight"), () => PutBlock(block, true)).With(b => b.HorizontalAlignment = HorizontalAlignment.Left));
        }

        if (_panes[0]?.Editable == true)
        {
            arrows.Children.Add(IconBtn("arrow_left", T.Get("sync.toLeft"), () => PutBlock(block, false)).With(b => b.HorizontalAlignment = HorizontalAlignment.Right));
        }

        return arrows;
    }

    private void PutBlock(int block, bool toRight)
    {
        var target = _panes[toRight ? 1 : 0]!;
        var text = SetupSync.Apply(_rows, block, toRight);
        if (SetupDiff.Clean(text) == target.Base)
        {
            _edits.Remove((target.App!, target.File));
        }
        else
        {
            _edits[(target.App!, target.File)] = text;
        }

        Relayout();
    }

    private void StepAligned(int by)
    {
        if (_blocks.Count > 0)
        {
            _at = (_at + by + _blocks.Count) % _blocks.Count;
            _blocks[_at].BringIntoView();
        }
    }
}
