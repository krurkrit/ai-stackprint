// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

using Avalonia.Controls;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>
/// History: what AI Stackprint itself changed on this computer (<see cref="ChangeBackups"/>), newest first, a card per day, each with Restore where its backup
/// allows (<see cref="ChangeRestore"/>) and its details on a click (<see cref="HistoryDetails"/>); backups kept before records existed are listed apart. Read
/// under <see cref="Busy"/>: it fingerprints what each change wrote. The tool bar has the search and Change, App and Now menus, like the other pages.
/// </summary>
internal partial class HistoryView(Ctx x)
{
    private const string Can = "can", Done = "done", NoBackup = "none", Changed = "changed", NoApp = "";
    private string _query = "";
    private readonly HashSet<string> _offKinds = [], _offApps = [], _offNow = [];
    private FilterBar<Row>? _bar;
    private ContentControl _list = new();
    private TextBox? _box;
    private TextBlock _size = new();
    private Data? _data;

    /// <summary>A change and why it cannot be restored now (null: it can).</summary>
    internal sealed record Row(ChangeRecord Change, Phrase? Why);

    /// <summary>What the page shows: the changes, the older backups and the size of the backups folder.</summary>
    internal sealed record Data(IReadOnlyList<Row> Rows, IReadOnlyList<OlderBackup> Older, long Size);

    /// <summary>The page was left: new controls for the next visit, so nothing here keeps the old page in memory (see <see cref="ItemBrowser.Leave"/>).</summary>
    public void Leave()
    {
        _list = new();
        _size = new();
        _box = null;
        _bar?.Leave();
    }

    /// <summary>The next visit shows only changes of <paramref name="kind"/> (a <see cref="ChangeKind"/>; the Agents sync page's Backups button).</summary>
    public void Only(string kind) => Bar().Only("filter.change", kind);

    private FilterBar<Row> Bar()
    {
        if (_bar != null)
        {
            return _bar;
        }

        _bar = new FilterBar<Row>(() => _query, Fill, () =>
        {
            _query = "";
            _box?.Text = "";
        });
        _bar.Add("filter.change", _offKinds, r => [r.Change.Kind], v => Kind(v).Label, vs => vs.OrderBy(v => Kind(v).Label, StringComparer.OrdinalIgnoreCase));
        _bar.Add("filter.app", _offApps, r => [r.Change.Apps], v => v == NoApp ? T.Get("filter.noApp") : v, vs => vs.OrderBy(v => v == NoApp).ThenBy(v => v, StringComparer.OrdinalIgnoreCase));
        _bar.Add("filter.now", _offNow, r => [Now(r)], NowName, vs => vs.OrderBy(v => Array.IndexOf([Can, Changed, Done, NoBackup], v)));
        return _bar;
    }

    public Control Build()
    {
        var head = Head();
        head.Children.Add(PageIntro.Titled(T.Get("history.title"), T.Get("history.about.title"),
            (T.Get("history.about.what"), T.Get("history.about.what.text")),
            (T.Get("history.about.restore"), T.Get("history.about.restore.text")),
            (T.Get("history.about.kept"), T.Get("history.about.kept.text"))));
        _box ??= SearchBox(T.Get("history.search")).With(b => b.Text = _query).OnPause(t =>
        {
            _query = t.Trim();
            Fill();
        });
        _size = Txt(_data == null ? "" : SizeText(_data.Size), TextSize.Description, false, Muted).With(t => t.VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center);
        var folder = Row(_size, Btn(T.Get("history.openFolder"), () => PathUtil.OpenFolder(DataFolder.Backups), false, "folder_open"));
        var page = Page(head, Bar().Build(_box), folder, _list.Free());
        Load();
        return page;
    }

    /// <summary>Reads the records again (after a restore, or on each visit), then draws them.</summary>
    private void Load() => Busy.Into(_list, T.Get("history.reading"), _ => Read(DataFolder.Backups), d =>
    {
        _data = d;
        return Cards();
    });

    internal static Data Read(string backups) =>
        new([.. ChangeBackups.List(backups).Select(c => new Row(c, ChangeBackups.Why(c)))], ChangeBackups.Older(backups), ChangeBackups.Size(backups));

    private void Fill()
    {
        if (_data != null)
        {
            _list.Content = Cards();
        }
    }

    /// <summary>Which Now group a change is in: it can be put back, its files changed or its backup is gone, it was restored, or it kept no backup.</summary>
    private static string Now(Row r) =>
        r.Why == null ? Can : r.Change.Restored != null ? Done : r.Change.Kind == ChangeKind.Trash || r.Change.Entries.Count == 0 ? NoBackup : Changed;

    private static string NowName(string now) => now switch
    {
        Can => T.Get("history.now.can"),
        Changed => T.Get("history.now.changed"),
        Done => T.Get("history.now.restored"),
        _ => T.Get("history.now.noBackup")
    };

    private static string Text(Row r) => $"{r.Change.Apps} {r.Change.Item} {r.Change.What} {Kind(r.Change.Kind).Label} {string.Join(' ', r.Change.Entries.Select(e => e.Path))}";

    private void Restore(ChangeRecord c) => Fire.Forget(RestoreThenAsync(c));

    private async Task RestoreThenAsync(ChangeRecord c)
    {
        if (await ChangeRestore.AskAsync(x, c))
        {
            Load();
        }
    }

    private void Details(Row r) => Fire.Forget(HistoryDetails.Show(x, r.Change, r.Why is { } why ? T.Get(why) : null, Kind(r.Change.Kind).Label, Load));
}
