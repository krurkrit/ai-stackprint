// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

using Avalonia.Controls;
using Avalonia.Layout;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>
/// Agents sync page (route Setup): a grid per kind (instruction file, skills, servers) with a column per installed app, headed by its logo. Each copy is compared
/// with a reference: the most common copy, or the app chosen in "Compare with" (<see cref="SetupCompare"/>). A dot says same as the reference, a different copy
/// (a diamond with its version letter) or none; a different or missing one opens the comparison page (<see cref="SetupDiffView"/>), and arrows there copy a change across. Nothing is written without a confirm.
/// </summary>
internal sealed partial class SetupSyncView(Ctx x)
{
    private static readonly (string Kind, string Icon)[] _kinds = [(SetupCompare.Instructions, "document_text"), (SetupCompare.Skills, "sparkle"), (SetupCompare.Servers, "server")];
    private string _query = "";
    private string? _reference;   // an app id; null: the most common copy
    private readonly HashSet<string> _status = [nameof(SyncStatus.Differs), nameof(SyncStatus.Missing)];   // the rows shown
    private readonly HashSet<string> _off = [];   // apps hidden from the grids
    private SetupGrid? _grid;
    private ContentControl _body = new(), _toolbar = new(), _chips = new();
    private Button? _reset;

    /// <summary>The page was left: new controls for the next visit (see <see cref="ItemBrowser.Leave"/>).</summary>
    public void Leave()
    {
        _body = new();
        _toolbar = new();
        _chips = new();
        _reset = null;
    }

    public Control Build()
    {
        var head = Head();
        head.Children.Add(PageIntro.Titled("Agents sync", "About Agents sync",
            ("What", "Compare your instruction files, skills and servers across apps, and copy a change across. Nothing is written until you confirm; every replaced file is backed up first."),
            ("Compare with", "Each copy is compared with a reference: the copy most apps hold, or the one in the app you choose. Its column has an outline."),
            ("Dots", "Green: the same as the reference. Amber: a different copy. An empty ring: no copy."),
            ("Click", "An amber dot or an empty ring opens that app's copy next to the reference. A green dot and the reference column have nothing to compare."),
            ("Same", "The copies hold the same text (line endings and trailing spaces do not count). A skill is its whole folder."),
            ("Backups", "Each replace or save keeps the old files in the backups folder first. Backups lists them, and Restore puts one back."),
            ("Servers", "Compared by name and definition; secret values are never shown, and servers are not written.")));
        _body = new();
        _toolbar.Content = Toolbar();
        Recompare();
        return Page(head, _toolbar.Free(), _body.Free());
    }

    /// <summary>The bar of the other list pages: the search on the left, the filters on the right, Reset last.</summary>
    private Control Toolbar()
    {
        var search = SearchBox("Search name").With(b => b.Text = _query).OnPause(q =>
        {
            _query = q.Trim();
            Redraw();
        });
        search.MinWidth = Widths.Search;
        _reset = IconBtn("arrow_reset", "Reset the search, filters and compare with", () =>
        {
            _query = "";
            _reference = null;
            _off.Clear();
            _status.Clear();
            _status.UnionWith([nameof(SyncStatus.Differs), nameof(SyncStatus.Missing)]);
            _toolbar.Content = Toolbar();
            Recompare();
        });
        _reset.Resources["ButtonBackgroundDisabled"] = Avalonia.Media.Brushes.Transparent;
        _reset.Resources["ButtonBorderBrushDisabled"] = Avalonia.Media.Brushes.Transparent;
        var reset = _reset;
        reset.PropertyChanged += (_, e) =>
        {
            if (e.Property == Avalonia.Input.InputElement.IsEnabledProperty && reset.Content is Control c)
            {
                c.Opacity = reset.IsEnabled ? 1 : .35;
            }
        };
        var backups = Btn($"Backups ({ChangeBackups.List(DataFolder.Backups).Count(b => b.Kind == ChangeKind.Sync)})", () => Fire.Forget(BackupsAsync()), false, "archive");
        ToolTip.SetTip(backups, "What Agents sync replaced, and Restore");
        var right = new WrapPanel { ItemSpacing = Space.M, LineSpacing = Space.M, HorizontalAlignment = HorizontalAlignment.Right, Children = { ReferencePicker(), AppFilter(), _chips.Free(), reset, backups } };
        return new ToolbarPanel { Children = { search, right } };
    }

    private async Task BackupsAsync()
    {
        await SyncBackupsDialog.Show(x);
        _toolbar.Content = Toolbar();   // the count, after a restore
        Redraw();
    }

    private bool AtStart => _query == "" && _reference == null && _off.Count == 0 && _status.SetEquals([nameof(SyncStatus.Differs), nameof(SyncStatus.Missing)]);

    private HashSet<string> Installed() => [.. x.ShownApps.Where(a => a.Installed).Select(a => a.Id)];

    private List<string> AppIds() => [.. (_grid?.Apps.Values.SelectMany(a => a).Distinct() ?? []).OrderBy(x.AppName, StringComparer.OrdinalIgnoreCase)];

    private Control ReferencePicker()
    {
        var ids = Installed().OrderBy(x.AppName, StringComparer.OrdinalIgnoreCase).ToList();
        var combo = new ComboBox { ItemsSource = new[] { "Most common copy" }.Concat(ids.Select(x.AppName)).ToList(), SelectedIndex = _reference == null ? 0 : ids.IndexOf(_reference) + 1, MinWidth = Widths.Field };
        Avalonia.Automation.AutomationProperties.SetName(combo, "Compare with");
        combo.SelectionChanged += (_, _) =>
        {
            var pick = combo.SelectedIndex > 0 ? ids[combo.SelectedIndex - 1] : null;
            if (pick != _reference)
            {
                _reference = pick;
                Avalonia.Threading.Dispatcher.UIThread.Post(Recompare);   // posted: not while the drop-down closes
            }
        };
        return Row(Txt("Compare with", TextSize.Small, true), combo);
    }

    private FilterMenu AppFilter() => new("Apps", () => [.. AppIds().Select(id => (x.AppName(id), id, _grid!.Rows.Count(r => r.Cells.TryGetValue(id, out var c) && c.State is SyncCell.Same or SyncCell.Differs)))], _off, Redraw);

    private void Recompare() => Busy.Into(_body, "Comparing your apps…", _ => SetupCompare.Build(x.S.Items, x.S.Mcp, x.S.Defs, Installed(), null, _reference), grid =>
    {
        _grid = grid;
        return Compose();
    });

    private void Redraw()
    {
        if (_grid != null)
        {
            _body.Content = Compose();
        }
    }

    private Control Compose()
    {
        var grid = _grid!;
        var stack = new StackPanel { Spacing = Space.XXL };
        var chips = Toggles([($"{grid.Count(SyncStatus.Differs)} differ", nameof(SyncStatus.Differs)), ($"{grid.Count(SyncStatus.Missing)} missing", nameof(SyncStatus.Missing)), ($"{grid.Count(SyncStatus.Same)} same", nameof(SyncStatus.Same))],
            _status, s =>
            {
                if (!_status.Remove(s))
                {
                    _status.Add(s);
                }

                Redraw();
            });
        _chips.Content = Row(Txt("Show", TextSize.Small, false, Muted).With(t => t.VerticalAlignment = VerticalAlignment.Center), chips);
        _reset?.IsEnabled = !AtStart;

        var any = false;
        foreach (var (kind, icon) in _kinds)
        {
            var columns = grid.Apps[kind].Where(id => !_off.Contains(id)).ToList();
            var rows = grid.Rows.Where(r => r.Kind == kind && _status.Contains(r.Status.ToString()) && r.Name.Contains(_query, StringComparison.OrdinalIgnoreCase)).ToList();
            if (columns.Count > 0 && rows.Count > 0)
            {
                any = true;
                stack.Children.Add(Section(icon, kind, Table(rows, columns)));
            }
        }

        stack.Children.Add(any ? Legend() : Txt(grid.Rows.Count == 0 ? "Nothing to compare here: no app has an instruction file, skills or servers." : "No row to show. Turn on more of the filters above or clear the search.", TextSize.Small, false, Muted));
        return stack;
    }
}
