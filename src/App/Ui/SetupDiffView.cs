// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>
/// The comparison page of one Agents sync row (route <c>Setup:kind|name</c>, title "Agents sync › name"): two versions side by side as in an IDE's differences viewer.
/// A line number column in front of each side; changed lines blue, only on the right green, only on the left amber; where one side has no line the other's is
/// matched by a colored empty row. In the middle gutter each change has two arrows: keep the left or keep the right. They copy that change to the other side;
/// the changed side is saved (after a confirm, with a backup) from the bar above the diff.
/// </summary>
internal sealed partial class SetupDiffView(Ctx x)
{
    private const int Context = 3;
    private string _key = "";
    private int _left, _right = 1;   // an index into the row's versions; -1: no copy
    private string? _app, _reference;   // the app whose copy was clicked (it starts on the left), and the reference app chosen on the grid (null: the most common copy)
    private string? _file;
    private bool _all;
    private int _at = -1;
    private string? _pendLeft, _pendRight;   // a side's text after changes copied across, not saved yet
    private IReadOnlyList<DiffRow> _rows = [];
    private readonly List<Control> _blocks = [];
    private SetupRow? _row;
    private ContentControl _body = new(), _diff = new();

    /// <summary>The page was left: new controls for the next visit (see <see cref="ItemBrowser.Leave"/>).</summary>
    public void Leave()
    {
        _body = new();
        _diff = new();
        _blocks.Clear();
        _row = null;
        _copied = null;
        (_replaced, _stale, _seen) = (null, false, null);
    }

    public Control Build(string key)
    {
        if (key != _key)
        {
            (_key, _file, _all, _at, _left) = (key, null, false, -1, int.MinValue);
            (_pendLeft, _pendRight) = (null, null);
            (_copied, _replaced, _stale) = (null, null, false);
        }

        _seen = null;   // the page shows the folders as they are now

        var parts = key.Split('|');
        var (kind, name) = parts.Length < 2 ? (key, key) : (parts[0], parts[1]);
        _app = parts.Length > 2 && parts[2].Length > 0 ? parts[2] : null;
        _reference = parts.Length > 3 && parts[3].Length > 0 ? parts[3] : null;
        _body = new();
        Busy.Into(_body, "Comparing the copies…", _ => SetupCompare.Build(x.S.Items, x.S.Mcp, x.S.Defs, new HashSet<string>(x.ShownApps.Where(a => a.Installed).Select(a => a.Id)), null, _reference).Rows
            .FirstOrDefault(r => r.Kind == kind && r.Name == name), row =>
        {
            _row = row;
            return Compose();
        });
        return Page(H1("Agents sync", "Setup", name), _body.Free());
    }

    private string Label(int i)
    {
        if (i < 0)
        {
            return "No copy" + (_app != null && _row!.Cells.TryGetValue(_app, out var c) && c.State == SyncCell.Missing ? " · " + x.AppName(_app) + " has none" : "");
        }

        var v = _row!.Versions[i];
        var newest = _row.Versions.Max(o => o.Edited) == v.Edited ? " · newest" : "";
        return $"{(char)('A' + i)} · {string.Join(", ", v.Apps.Select(x.AppName))} · edited {v.Edited.ToLocalTime():d MMM}{newest}";
    }

    private Control Compose()
    {
        if (_row is not { } row || (row.Versions.Count < 2 && !row.Cells.Values.Any(c => c.State == SyncCell.Missing)))
        {
            if (_row != null && _copied != null)
            {
                return Copied();
            }

            if (_row != null && _replaced != null)
            {
                return Replaced();
            }

            return Txt(_row == null ? "This item is not found any more. Go back and look again." : "Every app that has it holds the same copy.", TextSize.Small, false, Muted);
        }

        if (_left == int.MinValue)
        {
            // The clicked app's copy against the most common one (against the next most common when it is the most common itself)
            _left = _app != null && row.Cells.TryGetValue(_app, out var own) ? own.Version : 0;
            _right = _left != 0 ? 0 : row.Versions.Count > 1 ? 1 : -1;
        }

        _left = Math.Clamp(_left, -1, row.Versions.Count - 1);
        _right = Math.Clamp(_right, -1, row.Versions.Count - 1);
        var stack = new StackPanel { Spacing = Space.XL };
        var who = _app != null ? x.AppName(_app) + " against " + (row.Reference != null ? x.AppName(row.Reference) + " (the reference)" : "the most common copy") : "";
        stack.Children.Add(Txt($"{row.Kind} · {row.Versions.Sum(v => v.Apps.Count)} apps have it, in {row.Versions.Count} version{(row.Versions.Count == 1 ? "" : "s")}{(who.Length > 0 ? " · " + who : "")}", TextSize.Small, false, Muted));
        var pick = new Grid { ColumnDefinitions = new ColumnDefinitions("*,*"), ColumnSpacing = Space.XL };
        pick.Children.Add(Picker("Left", _left, i => _left = i));
        pick.Children.Add(Picker("Right", _right, i => _right = i).With(p => Grid.SetColumn(p, 1)));
        stack.Children.Add(pick);
        if (_copied != null)
        {
            stack.Children.Add(Copied());
        }
        else if (_replaced != null)
        {
            stack.Children.Add(Replaced());
        }
        else if ((CopyOffer(row) ?? ReplaceOffer(row)) is { } offer)
        {
            stack.Children.Add(offer);
        }

        var files = Files(row);
        if (files != null)
        {
            stack.Children.Add(files);
        }

        _diff = new();
        var next = Btn("Next difference", () => Step(1), false, "chevron_down").With(b => b.MinHeight = Sizes.CompactControl);
        var prev = Btn("Previous difference", () => Step(-1), false, "chevron_up").With(b => b.MinHeight = Sizes.CompactControl);
        var all = TraySettings.Switch("Show unchanged lines", _all, on =>
        {
            _all = on;
            Redraw();
        });
        var swap = Btn("Swap sides", Swap, false, "arrow_swap").With(b => b.MinHeight = Sizes.CompactControl);
        var tools = new List<Control> { prev, next, swap, all };
        stack.Children.Add(Row([.. tools]));
        Redraw();
        stack.Children.Add(_diff);
        stack.Children.Add(Wrap(Key(DiffChanged, "changed"), Key(DiffAdded, "only on the right"), Key(DiffRemoved, "only on the left")));
        stack.Children.Add(Txt("An arrow copies that change to the other side. Nothing is written until you press Save changes or Replace: the old files are then copied to the backups folder.", TextSize.Caption, false, Muted)
            .With(t => t.TextWrapping = TextWrapping.Wrap));
        return stack;
    }

    private void Swap()
    {
        (_left, _right) = (_right, _left);
        (_pendLeft, _pendRight) = (_pendRight, _pendLeft);
        _at = -1;
        Dispatcher.UIThread.Post(() => _body.Content = Compose());
    }

    private Control Picker(string side, int current, Action<int> set)
    {
        var combo = new ComboBox { ItemsSource = Enumerable.Range(-1, _row!.Versions.Count + 1).Select(Label).ToList(), SelectedIndex = current + 1, HorizontalAlignment = HorizontalAlignment.Stretch };
        AutomationName(combo, side + " version");
        combo.SelectionChanged += (_, _) =>
        {
            if (combo.SelectedIndex >= 0 && combo.SelectedIndex - 1 != current)
            {
                set(combo.SelectedIndex - 1);
                (_file, _at) = (null, -1);
                (_pendLeft, _pendRight) = (null, null);
                Dispatcher.UIThread.Post(() => _body.Content = Compose());   // posted: not while the drop-down closes
            }
        };
        return new StackPanel { Spacing = Space.XS, Children = { Txt(side, TextSize.Caption, false, Muted), combo } };
    }

    private static void AutomationName(Control c, string name) => Avalonia.Automation.AutomationProperties.SetName(c, name);

    /// <summary>For a skill: which of its files to compare.</summary>
    private Control? Files(SetupRow row)
    {
        if (row.Kind != SetupCompare.Skills || _left < 0 || _right < 0 || !Directory.Exists(row.Versions[_left].Path) || !Directory.Exists(row.Versions[_right].Path))
        {
            return null;
        }

        var files = SetupFiles.Compare(row.Versions[_left].Path, row.Versions[_right].Path);
        _file ??= (files.FirstOrDefault(f => f.State != SetupFileState.Same) ?? files.FirstOrDefault())?.Name;
        var list = new StackPanel();
        foreach (var f in files)
        {
            var name = f.Name;
            var item = new Border { Padding = new Thickness(Space.M, Space.XS), Cursor = Hand, CornerRadius = new CornerRadius(Radius.S), Child = Row(Txt(name, TextSize.Body, name == _file), Txt(State(f.State), TextSize.Small, false, f.State == SetupFileState.Same ? Muted : WarningKey)) };
            if (name == _file)
            {
                item.Themed(Border.BackgroundProperty, Selected);
            }

            void Pick()
            {
                if (name != _file)
                {
                    (_file, _at) = (name, -1);
                    (_pendLeft, _pendRight) = (null, null);
                    Dispatcher.UIThread.Post(() => _body.Content = Compose());   // posted: the list is rebuilt
                }
            }

            item.PointerReleased += (_, _) => Pick();
            item.Keys(Pick);
            list.Children.Add(item);
        }

        return Card(new ScrollViewer { MaxHeight = Sizes.DiffFiles, Content = list });
    }

    private static string State(SetupFileState s) => s switch { SetupFileState.Changed => "changed", SetupFileState.OnlyLeft => "only on the left", SetupFileState.OnlyRight => "only on the right", _ => "same" };

    private (string? Left, string? Right) Texts()
    {
        var (a, b) = (_left < 0 ? null : _row!.Versions[_left], _right < 0 ? null : _row!.Versions[_right]);
        var (l, r) = _row!.Kind switch
        {
            SetupCompare.Skills => (SetupDiff.Read(a?.Path, _file), SetupDiff.Read(b?.Path, _file)),
            SetupCompare.Servers => (SetupDiff.ServerText(a?.Text), SetupDiff.ServerText(b?.Text)),
            _ => (SetupDiff.Read(a?.Path), SetupDiff.Read(b?.Path))
        };
        return (_pendLeft ?? l, _pendRight ?? r);
    }

    private void Step(int by)
    {
        if (_blocks.Count > 0)
        {
            _at = (_at + by + _blocks.Count) % _blocks.Count;
            _blocks[_at].BringIntoView();
        }
    }

    private bool Writable => _row!.Kind != SetupCompare.Servers;

    private void Redraw()
    {
        var (l, r) = Texts();
        var rows = SetupDiff.Aligned(l, r);
        _rows = rows;
        _blocks.Clear();
        var count = rows.Where(o => o.Block >= 0).Select(o => o.Block).Distinct().Count();
        var head = Row(Txt(count == 0 ? "No differences in this file." : $"{count} difference{(count == 1 ? "" : "s")}", TextSize.Small, false, Muted));
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions($"{Sizes.DiffNumber},*,{Sizes.DiffGutter},{Sizes.DiffNumber},*") };
        var show = Visible(rows);
        var last = -1;
        var row = 0;
        for (var n = 0; n < show.Count; n++)
        {
            var i = show[n];
            if (last >= 0 && i > last + 1)
            {
                Gap(grid, row++, i - last - 1);
            }

            var end = i;
            if (rows[i].Block >= 0)
            {
                while (end + 1 < rows.Count && rows[end + 1].Block == rows[i].Block)
                {
                    end++;
                }

                Block(grid, row++, rows.Skip(i).Take(end - i + 1).ToList());
                n += end - i;
            }
            else
            {
                Plain(grid, row++, rows[i]);
            }

            last = end;
        }

        if (last >= 0 && last < rows.Count - 1)
        {
            Gap(grid, row, rows.Count - 1 - last);
        }

        var panel = new StackPanel { Spacing = Space.M, Children = { head } };
        if (_pendLeft != null || _pendRight != null)
        {
            panel.Children.Add(SaveBar());
        }

        panel.Children.Add(Card(grid));
        _diff.Content = panel;
    }

    /// <summary>The rows shown: all, or the changed ones with a few lines around them.</summary>
    private List<int> Visible(IReadOnlyList<DiffRow> rows)
    {
        var shown = new List<int>();
        for (var i = 0; i < rows.Count; i++)
        {
            if (_all || rows.Skip(Math.Max(0, i - Context)).Take(2 * Context + 1).Any(o => o.Kind != DiffKind.Same))
            {
                shown.Add(i);
            }
        }

        return shown;
    }

    private static void Gap(Grid grid, int row, int count)
    {
        grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
        var note = Txt($"{count:N0} unchanged line{(count == 1 ? "" : "s")}", TextSize.Caption, false, Muted).With(t => t.HorizontalAlignment = HorizontalAlignment.Center);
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

    private static Control Num(int? n) => Txt(n?.ToString() ?? "", TextSize.Caption, false, Muted).With(t => t.HorizontalAlignment = HorizontalAlignment.Right);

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
        Control side(IEnumerable<Control> lines, int col, bool empty)
        {
            var cell = empty ? Strip() : Cell(new StackPanel().With(p => p.Children.AddRange(lines)), key);
            cell.VerticalAlignment = VerticalAlignment.Top;
            Put(grid, row, col, cell);
            return cell;
        }

        var leftSide = side(left.Select(o => Line(o.Left!)), 1, left.Count == 0);
        if (left.Count == 0)
        {
            Put(grid, row, 0, Strip());
        }
        else
        {
            Put(grid, row, 0, NumCell(new StackPanel().With(p => p.Children.AddRange(left.Select(o => Num(o.Number)))), key).With(b => b.VerticalAlignment = VerticalAlignment.Top));
        }

        if (right.Count == 0)
        {
            Put(grid, row, 3, Strip());
        }
        else
        {
            Put(grid, row, 3, NumCell(new StackPanel().With(p => p.Children.AddRange(right.Select(o => Num(o.RightNumber)))), key).With(b => b.VerticalAlignment = VerticalAlignment.Top));
        }

        var rightSide = side(right.Select(o => Line(o.Right!)), 4, right.Count == 0);
        var gutter = new Grid { Children = { new DiffConnector(leftSide, rightSide, key) } };
        if (Writable && _left >= 0 && _right >= 0)
        {
            gutter.Children.Add(Arrows(rows[0].Block));
        }

        Put(grid, row, 2, Edged(gutter));
        _blocks.Add(gutter);
    }

    /// <summary>The two arrows of a change: copy the left side's lines to the right (arrow right), or the right side's to the left (arrow left).</summary>
    private Control Arrows(int block) => new Grid
    {
        VerticalAlignment = VerticalAlignment.Top,
        Children =
        {
            IconBtn("arrow_right", "Copy this change from the left to the right", () => Copy(block, true)).With(b => b.HorizontalAlignment = HorizontalAlignment.Left),
            IconBtn("arrow_left", "Copy this change from the right to the left", () => Copy(block, false)).With(b => b.HorizontalAlignment = HorizontalAlignment.Right)
        }
    };

    private void Copy(int block, bool toRight)
    {
        var text = SetupSync.Apply(_rows, block, toRight);
        if (toRight)
        {
            _pendRight = text;
        }
        else
        {
            _pendLeft = text;
        }

        Redraw();
    }

    private Control SaveBar()
    {
        var sides = (_pendLeft != null ? "left" : "") + (_pendLeft != null && _pendRight != null ? " and " : "") + (_pendRight != null ? "right" : "");
        return Card(Row(Txt($"Changed, not saved yet: the {sides} copy.", TextSize.Small, true), Btn("Save changes", () => Fire.Forget(SaveAsync()), true), Btn("Discard", () =>
        {
            (_pendLeft, _pendRight) = (null, null);
            Redraw();
        })));
    }

    /// <summary>The files a side's copy is written to: one per app that holds that version.</summary>
    private List<SetupWrite> Targets(int version, string text)
    {
        var writes = new List<SetupWrite>();
        foreach (var app in _row!.Versions[version].Apps)
        {
            var path = _row.Cells[app].Path;
            var file = path != null && Directory.Exists(path) ? Path.Combine(path, _file ?? "SKILL.md") : path;
            if (file != null)
            {
                var old = File.Exists(file) ? File.ReadAllText(file) : null;
                writes.Add(new SetupWrite(file, SetupSync.Restyle(text, old), old));
            }
        }

        return [.. writes.DistinctBy(w => w.File)];   // two apps can read one shared folder
    }

    private async Task SaveAsync()
    {
        var writes = new List<SetupWrite>();
        if (_pendLeft != null)
        {
            writes.AddRange(Targets(_left, _pendLeft));
        }

        if (_pendRight != null)
        {
            writes.AddRange(Targets(_right, _pendRight));
        }

        var apps = (_pendLeft != null ? _row!.Versions[_left].Apps : []).Concat(_pendRight != null ? _row!.Versions[_right].Apps : []).Distinct().Select(x.AppName);
        var what = _row!.Kind == SetupCompare.Skills ? $"Skill file {_file ?? "SKILL.md"} · changes saved" : "Instruction file · changes saved";
        var list = string.Join("\n", writes.Select(w => "• " + w.File));
        if (!await Dialogs.Confirm(x.Owner, "Save the changes?", $"These files are replaced:\n{list}\n\nEach old file is copied to the backups folder first; Backups on the Agents sync page puts them back.", "Save"))
        {
            return;
        }

        try
        {
            var backup = SetupSync.Write(writes, DataFolder.Backups, null, string.Join(", ", apps), _row.Name, what);
            (_pendLeft, _pendRight) = (null, null);
            await Dialogs.Message(x.Owner, "Saved", $"The old files are in {backup}.");
            x.Rescan();
            x.Go("Setup:" + _key);
        }
        catch (IOException e)
        {
            await Dialogs.Message(x.Owner, "Not saved", e.Message);
        }
    }

    private static Control Key(string brush, string text) => Row(new Border { Width = Sizes.Dot * 1.5, Height = Sizes.Dot * 1.5, CornerRadius = new CornerRadius(Radius.S) }.Themed(Border.BackgroundProperty, brush),
        Txt(text, TextSize.Small, false, Muted));

    private static WrapPanel Wrap(params Control[] c)
    {
        var p = new WrapPanel { ItemSpacing = Space.XL, LineSpacing = Space.XS };
        p.Children.AddRange(c);
        return p;
    }
}
