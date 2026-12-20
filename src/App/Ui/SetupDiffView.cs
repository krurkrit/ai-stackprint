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
/// The comparison page of one Agents sync row (route <c>Setup:kind|name</c>, title "Agents sync › name"): the two versions side by side, each in its own
/// text editor (<see cref="CodeView"/>), with the differences as the lines' background (blue changed, green only on the right, amber only on the left) that
/// follows the text as it is typed. Each side has Save and Discard, clickable once it has edits; an arrow in the margin copies a change to the other side.
/// A side that is "No copy" because the clicked app has none becomes a new copy of the other side that Save creates. Nothing is written without a confirm.
/// </summary>
internal sealed partial class SetupDiffView(Ctx x)
{
    private string _key = "";
    private int _left, _right = 1;   // an index into the row's versions; -1: no copy
    private string? _app, _reference;   // the app whose copy was clicked (it starts on the left), and the reference app chosen on the grid (null: the most common copy)
    private string? _file;
    private SetupRow? _row;
    private ContentControl _body = new();

    /// <summary>The page was left: new controls for the next visit (see <see cref="ItemBrowser.Leave"/>); the edits are dropped (<see cref="AskLeaveAsync"/> asked first).</summary>
    public void Leave()
    {
        DisposePanes();
        _body = new();
        _row = null;
        _copied = null;
        _edits.Clear();
        Array.Clear(_editing);
        _diffHost = new();
        (_replaced, _stale, _seen) = (null, false, null);
    }

    public Control Build(string key)
    {
        if (key != _key)
        {
            (_key, _file, _at, _left) = (key, null, -1, int.MinValue);
            _edits.Clear();
            Array.Clear(_editing);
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
            return NewApp() is { } app ? "New copy for " + x.AppName(app) : "No copy";
        }

        var v = _row!.Versions[i];
        var newest = _row.Versions.Max(o => o.Edited) == v.Edited ? " · newest" : "";
        return $"{(char)('A' + i)} · {string.Join(", ", v.Apps.Select(x.AppName))} · edited {v.Edited.ToLocalTime():d MMM}{newest}";
    }

    private Control Compose()
    {
        DisposePanes();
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
            // The clicked app's copy against the most common one (against the next most common when it is the most common itself); an app without it
            // gets the most common copy on the left and a new copy of it on the right
            var own = _app != null && row.Cells.TryGetValue(_app, out var cell) ? cell.Version : 0;
            (_left, _right) = own < 0 ? (0, -1) : (own, own != 0 ? 0 : row.Versions.Count > 1 ? 1 : -1);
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
        else if ((NewCopyNote(row) ?? ReplaceOffer(row)) is { } offer)
        {
            stack.Children.Add(offer);
        }

        if (Files(row) is { } files)
        {
            stack.Children.Add(files);
        }

        stack.Children.Add(Editors(row));
        stack.Children.Add(Toolbar());
        stack.Children.Add(Txt("Edit turns a side into a text editor; Done lines the rows up again. An arrow copies a change to the other side's text. Nothing is written until you press Save changes (or Save) and confirm: the old files are then copied to the backups folder.", TextSize.Caption, false, Muted)
            .With(t => t.TextWrapping = TextWrapping.Wrap));
        return stack;
    }

    private void Swap()
    {
        (_left, _right) = (_right, _left);
        _at = -1;
        Array.Clear(_editing);
        Dispatcher.UIThread.Post(() => _body.Content = Compose());
    }

    private Control Picker(string side, int current, Action<int> set)
    {
        var combo = new ComboBox { ItemsSource = Enumerable.Range(-1, _row!.Versions.Count + 1).Select(Label).ToList(), SelectedIndex = current + 1, HorizontalAlignment = HorizontalAlignment.Stretch };
        Avalonia.Automation.AutomationProperties.SetName(combo, side + " version");
        combo.SelectionChanged += (_, _) =>
        {
            if (combo.SelectedIndex >= 0 && combo.SelectedIndex - 1 != current)
            {
                set(combo.SelectedIndex - 1);
                (_file, _at) = (null, -1);
                Array.Clear(_editing);
                Dispatcher.UIThread.Post(() => _body.Content = Compose());   // posted: not while the drop-down closes
            }
        };
        return new StackPanel { Spacing = Space.XS, Children = { Txt(side, TextSize.Caption, false, Muted), combo } };
    }

    /// <summary>Previous and next difference, how many there are, and what the colors mean.</summary>
    private Control Toolbar()
    {
        var next = Btn("Next difference", () => Step(1), false, "chevron_down").With(b => b.MinHeight = Sizes.CompactControl);
        var prev = Btn("Previous difference", () => Step(-1), false, "chevron_up").With(b => b.MinHeight = Sizes.CompactControl);
        var bar = new DockPanel();
        var key = Wrap(Key(DiffChanged, "changed"), Key(DiffAdded, "only on the right"), Key(DiffRemoved, "only on the left"));
        key.VerticalAlignment = VerticalAlignment.Center;
        DockPanel.SetDock(key, Dock.Right);
        bar.Children.Add(key);
        var all = _aligned ? TraySettings.Switch("Show unchanged lines", _all, on =>
        {
            _all = on;
            Relayout();
        }) : new Border();
        bar.Children.Add(Row(prev, next, all, Btn("Swap sides", Swap, false, "arrow_swap").With(b => b.MinHeight = Sizes.CompactControl), _count.Free().With(c => c.VerticalAlignment = VerticalAlignment.Center)));
        return bar;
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
