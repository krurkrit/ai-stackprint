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
        head.Children.Add(PageIntro.Titled(T.Get("sync.title"), T.Get("sync.about"),
            (T.Get("sync.about.what"), T.Get("sync.about.what.text")),
            (T.Get("sync.compareWith"), T.Get("sync.about.compareWith.text")),
            (T.Get("sync.about.dots"), T.Get("sync.about.dots.text")),
            (T.Get("sync.about.click"), T.Get("sync.about.click.text")),
            (T.Get("sync.about.same"), T.Get("sync.about.same.text")),
            (T.Get("sync.backups"), T.Get("sync.about.backups.text")),
            (T.Get("kind.servers"), T.Get("sync.about.servers.text"))));
        _body = new();
        _toolbar.Content = Toolbar();
        Recompare();
        return Page(head, _toolbar.Free(), _body.Free());
    }

    /// <summary>The bar of the other list pages: the search on the left, the filters on the right, Reset last.</summary>
    private Control Toolbar()
    {
        var search = SearchBox(T.Get("sync.search")).With(b => b.Text = _query).OnPause(q =>
        {
            _query = q.Trim();
            Redraw();
        });
        search.MinWidth = Widths.Search;
        _reset = IconBtn("arrow_reset", T.Get("sync.reset"), () =>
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
        var backups = Btn(T.Get("sync.backups"), () => x.BrowseHistory(ChangeKind.Sync), false, "history");
        ToolTip.SetTip(backups, T.Get("sync.backups.tip"));
        var right = new WrapPanel { ItemSpacing = Space.M, LineSpacing = Space.M, HorizontalAlignment = HorizontalAlignment.Right, Children = { ReferencePicker(), AppFilter(), _chips.Free(), reset, backups } };
        return new ToolbarPanel { Children = { search, right } };
    }

    private bool AtStart => _query == "" && _reference == null && _off.Count == 0 && _status.SetEquals([nameof(SyncStatus.Differs), nameof(SyncStatus.Missing)]);

    private HashSet<string> Installed() => [.. x.ShownApps.Where(a => a.Installed).Select(a => a.Id)];

    private List<string> AppIds() => [.. (_grid?.Apps.Values.SelectMany(a => a).Distinct() ?? []).OrderBy(x.AppName, StringComparer.OrdinalIgnoreCase)];

    private Control ReferencePicker()
    {
        var ids = Installed().OrderBy(x.AppName, StringComparer.OrdinalIgnoreCase).ToList();
        var combo = new ComboBox { ItemsSource = new[] { T.Get("sync.pick.mostCommon") }.Concat(ids.Select(x.AppName)).ToList(), SelectedIndex = _reference == null ? 0 : ids.IndexOf(_reference) + 1, MinWidth = Widths.Field };
        Avalonia.Automation.AutomationProperties.SetName(combo, T.Get("sync.compareWith"));
        combo.SelectionChanged += (_, _) =>
        {
            var pick = combo.SelectedIndex > 0 ? ids[combo.SelectedIndex - 1] : null;
            if (pick != _reference)
            {
                _reference = pick;
                Avalonia.Threading.Dispatcher.UIThread.Post(Recompare);   // posted: not while the drop-down closes
            }
        };
        return Row(Txt(T.Get("sync.compareWith"), TextSize.Badge, true), combo);
    }

    private FilterMenu AppFilter() => new(T.Get("kind.apps"), () => [.. AppIds().Select(id => (x.AppName(id), id, _grid!.Rows.Count(r => r.Cells.TryGetValue(id, out var c) && c.State is SyncCell.Same or SyncCell.Differs)))], _off, Redraw);

    private void Recompare() => Busy.Into(_body, T.Get("sync.comparing"), _ => SetupCompare.Build(x.S.Items, x.S.Mcp, x.S.Defs, Installed(), null, _reference), grid =>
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

    /// <summary>A kind of row (<see cref="SetupCompare"/>) as the page names it.</summary>
    /// <summary>A row's name as shown: the instruction file has no name of its own.</summary>
    internal static string RowName(string kind, string name) => kind == SetupCompare.Instructions ? T.Get("sync.globalInstructions") : name;

    internal static string KindName(string kind) => kind == SetupCompare.Instructions ? T.Get("sync.kind.instructions")
        : kind == SetupCompare.Skills ? T.Get("kind.skills")
        : kind == SetupCompare.Servers ? T.Get("kind.mcps") : kind;

    private Control Compose()
    {
        var grid = _grid!;
        var stack = new StackPanel { Spacing = Space.XXL };
        var chips = Toggles([(T.Get("sync.show.differ", ("count", grid.Count(SyncStatus.Differs))), nameof(SyncStatus.Differs)), (T.Get("sync.missing", ("count", grid.Count(SyncStatus.Missing))), nameof(SyncStatus.Missing)), (T.Get("sync.show.same", ("count", grid.Count(SyncStatus.Same))), nameof(SyncStatus.Same))],
            _status, s =>
            {
                if (!_status.Remove(s))
                {
                    _status.Add(s);
                }

                Redraw();
            });
        _chips.Content = Row(Txt(T.Get("sync.show"), TextSize.Description, false, Muted).With(t => t.VerticalAlignment = VerticalAlignment.Center), chips);
        _reset?.IsEnabled = !AtStart;

        var any = false;
        foreach (var (kind, icon) in _kinds)
        {
            var columns = grid.Apps[kind].Where(id => !_off.Contains(id)).ToList();
            var rows = grid.Rows.Where(r => r.Kind == kind && _status.Contains(r.Status.ToString()) && RowName(r.Kind, r.Name).Contains(_query, StringComparison.OrdinalIgnoreCase)).ToList();
            if (columns.Count > 0 && rows.Count > 0)
            {
                any = true;
                stack.Children.Add(Section(icon, KindName(kind), Table(rows, columns)));
            }
        }

        stack.Children.Add(any ? Legend() : Txt(grid.Rows.Count == 0 ? T.Get("sync.nothing") : T.Get("sync.noRow"), TextSize.Description, false, Muted));
        return stack;
    }
}
