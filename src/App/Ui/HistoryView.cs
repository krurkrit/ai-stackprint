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
    private const string Can = "Can be put back", Done = "Restored", NoBackup = "No backup", Changed = "Changed or missing", NoApp = "";
    private string _query = "";
    private readonly HashSet<string> _offKinds = [], _offApps = [], _offNow = [];
    private FilterBar<Row>? _bar;
    private ContentControl _list = new();
    private TextBox? _box;
    private TextBlock _size = new();
    private Data? _data;

    /// <summary>A change and why it cannot be restored now (null: it can).</summary>
    internal sealed record Row(ChangeRecord Change, string? Why);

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

    /// <summary>The next visit shows only <paramref name="change"/> in the Change menu ("Agents sync", from that page's History button).</summary>
    public void Only(string change) => Bar().Only("filter.change", change);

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
        _bar.Add("filter.change", _offKinds, r => [Kind(r.Change.Kind).Label]);
        _bar.Add("filter.app", _offApps, r => [r.Change.Apps], v => v == NoApp ? "No app" : v, vs => vs.OrderBy(v => v == NoApp).ThenBy(v => v, StringComparer.OrdinalIgnoreCase));
        _bar.Add("filter.now", _offNow, r => [Now(r)], order: vs => vs.OrderBy(v => Array.IndexOf([Can, Changed, Done, NoBackup], v)));
        return _bar;
    }

    public Control Build()
    {
        var head = Head();
        head.Children.Add(PageIntro.Titled("History", "What History lists",
            ("What", "What AI Stackprint itself changed on this computer, with the backup it kept. Other apps' changes are on Logs and in the Dashboard's Changes card."),
            ("Restore", "Puts the backup back after a confirm. What is there now is backed up first, so a restore can be undone. It is refused when the file changed since."),
            ("Kept", "Backups stay in the backups folder until you delete them there. The list holds paths, times and fingerprints, never file contents, and is never exported.")));
        _box ??= SearchBox("Search item, app or file").With(b => b.Text = _query).OnPause(t =>
        {
            _query = t.Trim();
            Fill();
        });
        _size = Txt(_data == null ? "" : SizeText(_data.Size), TextSize.Description, false, Muted).With(t => t.VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center);
        var folder = Row(_size, Btn("Open the backups folder", () => PathUtil.OpenFolder(DataFolder.Backups), false, "folder_open"));
        var page = Page(head, Bar().Build(_box), folder, _list.Free());
        Load();
        return page;
    }

    /// <summary>Reads the records again (after a restore, or on each visit), then draws them.</summary>
    private void Load() => Busy.Into(_list, "Reading the history…", _ => Read(DataFolder.Backups), d =>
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

    private static string Text(Row r) => $"{r.Change.Apps} {r.Change.Item} {r.Change.What} {Kind(r.Change.Kind).Label} {string.Join(' ', r.Change.Entries.Select(e => e.Path))}";

    private void Restore(ChangeRecord c) => Fire.Forget(RestoreThenAsync(c));

    private async Task RestoreThenAsync(ChangeRecord c)
    {
        if (await ChangeRestore.AskAsync(x, c))
        {
            Load();
        }
    }

    private void Details(Row r) => Fire.Forget(HistoryDetails.Show(x, r.Change, r.Why, Kind(r.Change.Kind).Label, Load));
}
