// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

using Avalonia.Controls;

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
    private ContentControl _body = new();

    /// <summary>The page was left: new controls for the next visit (see <see cref="ItemBrowser.Leave"/>).</summary>
    public void Leave() => _body = new();

    public Control Build()
    {
        var head = Head();
        head.Children.Add(H1("Agents sync"));
        var intro = PageIntro.Build("Compare your instruction files, skills and servers across apps, and copy a change across. Nothing is written until you confirm; every replaced file is backed up first.",
            "About Agents sync",
            ("Compare with", "Each copy is compared with a reference: the copy most apps hold, or the one in the app you choose. Its column has an outline."),
            ("Dots", "Green: the same as the reference. Amber: a different copy. An empty ring: no copy."),
            ("Click", "An amber dot or an empty ring opens that app's copy next to the reference. A green dot and the reference column have nothing to compare."),
            ("Same", "The copies hold the same text (line endings and trailing spaces do not count). A skill is its whole folder."),
            ("Servers", "Compared by name and definition; secret values are never shown, and servers are not written."));
        var search = SearchBox("Search name").With(b => b.Text = _query).OnPause(q =>
        {
            _query = q.Trim();
            Redraw();
        });
        _body = new();
        Recompare();
        return Page(head, intro, Row(search, ReferencePicker(), AppFilter()), _body.Free());
    }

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
        stack.Children.Add(chips);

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
