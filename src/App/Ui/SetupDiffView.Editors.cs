// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Threading;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>
/// The two editors of the comparison page: what each side shows and where its typed text is kept (<see cref="_edits"/>, by the app whose copy it is and the
/// file), the lines' colors and arrows that follow the text (recomputed a moment after typing stops), and scrolling the two sides together.
/// </summary>
internal sealed partial class SetupDiffView
{
    /// <summary>Text typed in a side, by the app whose copy it is (a version held by several apps: its first) and the file ("" for an instruction file).</summary>
    private readonly Dictionary<(string App, string File), string> _edits = [];
    private readonly Pane?[] _panes = new Pane?[2];
    private Canvas _mid = new();
    private Control _allSwitch = new Border();   // "Show unchanged lines": shown with the lined-up view only
    private readonly bool[] _editing = new bool[2];   // a side the user chose Edit on (its Done ends it)
    private readonly HashSet<string>[] _skip = [[], []];   // per side: the apps holding its version whose files the edits are not saved to (none: all of them)

    private void ResetSides()
    {
        Array.Clear(_editing);
        _skip[0].Clear();
        _skip[1].Clear();
    }

    /// <summary>For a version several apps hold: which of their files this side's edits are saved to (all by default), as a drop-down; null when only one app holds it.</summary>
    private FilterMenu? AppsMenu(Pane p)
    {
        if (!p.Editable || p.New || p.Version < 0 || _row!.Versions[p.Version].Apps is not { Count: > 1 } apps)
        {
            return null;
        }

        var left = apps.Count(a => !_skip[p.Side].Contains(a));
        var menu = new FilterMenu(left == apps.Count ? $"Save to: all {left}" : $"Save to: {left} of {apps.Count}", () => [.. apps.Select(a => (x.AppName(a), a, -1))], _skip[p.Side], Relayout) { MinHeight = Sizes.CompactControl };
        menu.Update(apps.Count);
        Avalonia.Controls.ToolTip.SetTip(menu, "Which apps' files this side's edits are saved to");
        return p.Menu = menu;
    }
    private SideDiff _side = SideDiff.None;
    private IReadOnlyList<DiffRow> _rows = [];
    private readonly TextBlock _count = Txt("", TextSize.Description, false, Muted);
    private DispatcherTimer? _timer;
    private bool _setting, _syncing;
    private int _at = -1;

    private string Current(Pane p) => p.App != null && _edits.TryGetValue((p.App, p.File), out var t) ? t : p.Base;

    private Control Editors(SetupRow row)
    {
        MakePanes(row);
        _diffHost = new ContentControl { Content = Layout(row) };
        return _diffHost;
    }

    private void MakePanes(SetupRow row)
    {
        for (var side = 0; side < 2; side++)
        {
            _panes[side] = MakePane(row, side);
        }
    }

    /// <summary>Builds the diff again from what is on disk and typed: after Edit, Done, an arrow in the aligned view, or Discard.</summary>
    private void Relayout()
    {
        DisposePanes();
        MakePanes(_row!);
        _diffHost.Content = Layout(_row!);
        Dispatcher.UIThread.Post(Refresh, DispatcherPriority.Loaded);
    }

    private Control Layout(SetupRow row)
    {
        _aligned = false;
        Control view = UseAligned() ? AlignedView() : EditorGrid(row);
        _allSwitch.IsVisible = _aligned;
        return view;
    }

    private Grid EditorGrid(SetupRow row)
    {
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions($"*,{Sizes.DiffGutter},*") };
        _mid = new Canvas { ClipToBounds = true };   // the middle gutter, where the arrows are, as in the aligned view
        Grid.SetColumn(_mid, 1);
        grid.Children.Add(_mid);
        for (var side = 0; side < 2; side++)
        {
            var p = _panes[side]!;
            grid.Children.Add(PaneView(row, p).With(c => Grid.SetColumn(c, p.Side * 2)));
        }

        Dispatcher.UIThread.Post(Refresh, DispatcherPriority.Loaded);   // the lines are placed once the editors are laid out
        return grid;
    }

    private Control PaneView(SetupRow row, Pane p)
    {
        var head = new DockPanel();
        var menu = p.Editing ? AppsMenu(p) : null;   // for a copy several apps hold: which of them the typed text is saved to
        if (p.Editing)
        {
            p.Discard = Btn("Discard", () => Discard(p), false).With(b => b.MinHeight = Sizes.CompactControl);
            var end = p.New ? Btn("Save", () => Fire.Forget(SaveAsync([p])), true) : Btn("Done", () => Done(p), true);
            end.MinHeight = Sizes.CompactControl;
            (p.New ? ref p.Save : ref p.Done) = end;
            var buttons = Row(p.Note.With(s => s.VerticalAlignment = VerticalAlignment.Center), p.Discard, end);
            if (menu != null)
            {
                DockPanel.SetDock(menu, Dock.Right);
            }

            DockPanel.SetDock(buttons, Dock.Right);
            head.Children.Add(buttons);
            if (menu != null)
            {
                head.Children.Add(menu);
            }
        }
        else if (p.Editable)
        {
            var edit = Btn("Edit", () => StartEdit(p), false, "edit").With(b => b.MinHeight = Sizes.CompactControl);
            DockPanel.SetDock(edit, Dock.Right);
            head.Children.Add(edit);
        }

        head.Children.Add(Row(Title(p), p.New ? Txt("not created yet", TextSize.Description, false, WarningKey) : (Control)new Border()).With(r => r.VerticalAlignment = VerticalAlignment.Center));
        var body = new Grid();
        if (p.Placeholder != null)
        {
            body.Children.Add(Txt(p.Placeholder, TextSize.Description, false, Muted).With(t => t.Margin = new Thickness(Space.M)));
        }
        else
        {
            var name = row.Kind == SetupCompare.Skills ? p.File : row.Kind == SetupCompare.Servers ? "command.sh" : Path.GetFileName(row.Versions[0].Path);
            var view = p.View = new CodeView(name, readOnly: !p.Editing) { Height = Heights.Viewer };
            _setting = true;
            view.Text = Current(p);
            _setting = false;
            view.Changed += (_, _) => Typed(p);
            view.Scrolled += _ => Sync(p);
            view.LayoutUpdated += (_, _) => PlaceArrows(p);   // the lines have a place once laid out, and again when the window is resized
            body.Children.Add(view);
        }

        UpdateHeader(p);
        return Card(new StackPanel { Spacing = Space.S, Children = { head, body } });
    }

    private void DisposePanes()
    {
        _timer?.Stop();
        for (var i = 0; i < _panes.Length; i++)
        {
            _panes[i]?.Menu?.Release();
            _panes[i]?.View?.Dispose();
            _panes[i] = null;
        }

        _side = SideDiff.None;
        _rows = [];
    }

    private void UpdateHeader(Pane p)
    {
        var files = p.App == null ? 0 : _edits.Keys.Count(k => k.App == p.App);
        p.Note.Text = files == 0 ? "" : files == 1 ? "● changed" : $"● {files} files changed";
        p.Save?.IsEnabled = p.Editable && (files > 0 || p.New);
        p.Discard?.IsEnabled = true;   // while editing, Discard is always there: it drops the side's edits (a new copy goes back to a plain copy)
    }

    /// <summary>Text was typed (or put there by an arrow): kept as an edit unless it is the text on disk again; the colors follow a moment later.</summary>
    private void Typed(Pane p)
    {
        if (_setting || p.View == null || p.App == null)
        {
            return;
        }

        if (SetupDiff.Clean(p.View.Text) == p.Base)
        {
            _edits.Remove((p.App, p.File));
        }
        else
        {
            _edits[(p.App, p.File)] = p.View.Text;
        }

        UpdateHeader(p);
        _timer ??= new DispatcherTimer(TimeSpan.FromMilliseconds(250), DispatcherPriority.Background, OnTimer);
        _timer.Stop();
        _timer.Start();
    }

    private void OnTimer(object? sender, EventArgs e)
    {
        _timer?.Stop();
        Refresh();
    }

    /// <summary>Colors the lines, places the arrows and counts the differences, from the text in the two editors now.</summary>
    private void Refresh()
    {
        _timer?.Stop();
        if (_aligned || _panes[0] is not { } left || _panes[1] is not { } right)
        {
            return;
        }

        string l = SetupDiff.Clean(left.View?.Text ?? ""), r = SetupDiff.Clean(right.View?.Text ?? "");
        var compare = left.View != null && right.View != null && SideDiff.Comparable(l, r);
        _rows = compare ? SetupDiff.Aligned(l, r) : [];
        _side = compare ? SideDiff.Of(_rows) : SideDiff.None;
        _mid.Children.Clear();
        left.View?.Bands([.. _side.Left.Select(Brush)]);
        right.View?.Bands([.. _side.Right.Select(Brush)]);
        Arrows(left, right);
        Arrows(right, left);
        _count.Text = left.View == null || right.View == null ? "" : !compare ? "Too long to compare here." : _side.Blocks.Count == 0 ? "No differences in this file." : $"{_side.Blocks.Count} difference{(_side.Blocks.Count == 1 ? "" : "s")}";
        UpdateHeader(left);
        UpdateHeader(right);
    }

    private static string? Brush(DiffKind k) => k switch { DiffKind.Changed => DiffChanged, DiffKind.Added => DiffAdded, DiffKind.Removed => DiffRemoved, _ => null };
}
