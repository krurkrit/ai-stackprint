// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;
using Avalonia.Controls;
using Avalonia.Layout;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>
/// Flat list of apps with search, status and category filters, grouped by category with collapsible headings (kept while the app runs).
/// Clicking a row opens the app detail page.
/// </summary>
internal partial class AppsView(Ctx x)
{
    private readonly HashSet<string> _offCats = [], _offStatus = [], _collapsed = [];   // unchecked categories and statuses; collapsed headings
    private string _q = "";
    private TextBox _search = SearchBox("Search apps");
    private ContentControl _table = new();
    private StackPanel _all = new();
    private bool _open;
    /// <summary>The page was left: new controls for the next visit, so nothing here keeps the old page in memory (see <see cref="ItemBrowser.Leave"/>).</summary>
    public void Leave()
    {
        _open = false;
        _search = SearchBox("Search apps");
        _search.Text = _q;
        _table = new();
        _bar?.Leave();
    }

    public Control Build()
    {
        _search.TextChanged -= OnSearch;
        _search.TextChanged += OnSearch;
        // Expand all / Collapse all in the tool bar before Reset, while the table is grouped (over the table they left an empty band above it)
        _all = new StackPanel { Orientation = Orientation.Horizontal, Spacing = Space.XS, VerticalAlignment = VerticalAlignment.Center };
        _all.Children.Add(IconBtn("chevron_down", "Expand all", () =>
        {
            _collapsed.Clear();
            Fill();
        }));
        _all.Children.Add(IconBtn("chevron_up", "Collapse all", () =>
        {
            _collapsed.UnionWith(Keys(x.ShownApps));
            Fill();
        }));
        var bar = Bar().Build(_search, tools: _all);
        _open = true;
        Fill();
        ReadProviders();
        var head = Head();
        var btns = Row(Btn("Open apps.json", () => PathUtil.OpenFolder(Path.GetDirectoryName(AppCatalog.UserFile)!), false, "document_edit"),
            Btn("Add app", x.AddApp, true, "add"));
        DockPanel.SetDock(btns, Dock.Right);
        head.Children.Add(btns);
        head.Children.Add(PageIntro.Titled("Apps", "About apps",
            ("Found", "An app is found from its documented install folders and config files. Nothing is run."),
            ("Status", "Installed: its files are here. Not found: none of its documented places exist on this computer."),
            ("Provider", "Whose models it uses, from the model names in its sessions of the last 30 days and its config files. Not known: none was found there; nothing is guessed."),
            ("Your own", "Add app saves an app of your own in apps.json; the others come with AI Stackprint.")));
        return x.S.ShadowedApps.Count == 0
            ? Page(head, bar, Card(_table.Free()))
            : Page(head, NowBuiltIn(), bar, Card(_table.Free()));
    }

    /// <summary>Your apps.json entries for tools that a later version supports itself: the built-in app is used, so each can be removed.</summary>
    private Border NowBuiltIn()
    {
        var rows = x.S.ShadowedApps.Select(d => new TableRow(
        [
            Txt(d.Name, TextSize.Body, true), Mono(d.Id),
            DangerBtn("Remove", () => AppActions.RemoveApp(x, d), "delete").With(b => b.MinHeight = Sizes.CompactControl)
        ]));
        var body = new StackPanel
        {
            Spacing = Space.M,
            Children =
            {
                Txt("AI Stackprint now supports these tools itself, so the built-in apps are used and your entries in apps.json are not.", TextSize.Description, false, Muted),
                Table.Build([new Col("App", "1.4*"), new Col("Id in apps.json", "2*"), new Col("", "Auto")], rows)
            }
        };
        return Section("info", $"Now built in · {x.S.ShadowedApps.Count}", body);
    }

    private void OnSearch(object? s, TextChangedEventArgs e)
    {
        if (s == _search && (_search.Text ?? "") != _q)
        {
            _q = _search.Text ?? "";
            Fill();
        }
    }   // the text set from _q is no change; an old box says nothing

    private void Fill()
    {
        // The menus' counts follow the search and the other menu; a value no app found has is not offered
        var found = x.ShownApps.Where(a => _q == "" || a.Name.Contains(_q, StringComparison.OrdinalIgnoreCase)).ToList();
        var apps = Bar().Apply(found, [.. x.ShownApps]).OrderByDescending(a => a.Installed).ThenBy(a => a.Name, StringComparer.OrdinalIgnoreCase).ToList();
        // A count column that is empty for every app is left out: less to read, and the rest fit. Decided over all apps, not the filtered ones, so the columns stay put while filtering
        var counts = Counts().Where(c => x.ShownApps.Any(a => c.Of(a) > 0)).ToList();
        var upd = ShowUpdates;   // the Update column, while the check has seen an app
        var cols = new[] { Cols.Name("App"), Cols.Type("Category", HeaderHelp.Categories), Cols.Status(), new Col("Provider", "1.2*", Min: Widths.ColType) }.Concat(upd ? [new Col("Version", "0.8*", Min: 110)] : []).Concat(counts.Select(c => Cols.Count(c.Head))).ToArray();
        var table = Table.Scrollable(Table.Build(cols, Rows(apps, counts, cols.Length, upd), "No apps match. Clear the search or filters."), Table.MinWidth(cols));
        _all.IsVisible = _group.Count > 0;
        _table.Content = table;
    }

    /// <summary>The count columns: their heading and how many of that kind an app has.</summary>
    private List<(string Head, Func<Models.AppInfo, int> Of)> Counts() =>
    [
        ("Plugins", a => x.Count(a.Id, "Plugin")), ("Skills", a => x.Count(a.Id, "Skill")), ("Commands", a => x.Count(a.Id, "Command")), ("Agents", a => x.Count(a.Id, "Agent")),
        ("Servers", a => x.S.Mcp.Count(m => m.Apps.Contains(a.Id))), ("Hooks", a => x.S.Hooks.Count(h => h.Apps.Contains(a.Id))), ("Config files", a => x.Count(a.Id, "Config"))
    ];

    private IEnumerable<TableRow> Rows(List<Models.AppInfo> apps, List<(string Head, Func<Models.AppInfo, int> Of)> counts, int cols, bool upd)
    {
        TableRow Row(Models.AppInfo a) => new(
        [
            AppName(a.Logo, a.Category, a.Name).With(n => { if (!a.Installed) { n.Opacity = 0.6; } }), Txt(Cap(a.Category), TextSize.Description, false, Muted),
            a.Installed ? Status("Installed") : Txt("Not found", TextSize.Description, false, Muted), ProviderCell(a),
            .. (upd ? [UpdateCell(a)] : Array.Empty<Control>()),
            .. counts.Select(c => Shown(c.Of(a), a.Installed))
        ], () => x.Go("App:" + a.Id));
        if (_group.Count == 0)
        {
            foreach (var a in apps) { yield return Row(a); }
            yield break;
        }
        foreach (var g in apps.GroupBy(Key).OrderBy(g => g.Key, StringComparer.Ordinal))
        {
            var open = !_collapsed.Contains(g.Key);
            var key = g.Key;
            var first = g.First();
            var name = ByCat ? Plural(first.Category) + (ByStat ? " · " + StatusName(first) : "") : StatusName(first);
            var cells = new Control[cols];
            cells[0] = W.Row(Motion.Chevron(Icon("chevron_down", IconSize.S).Themed(Avalonia.Controls.Documents.TextElement.ForegroundProperty, Muted), "apps:" + key, open),
                ByCat ? Icon(Icons.ForCategory(first.Category), IconSize.S) : new Panel(), Title(name, TextSize.Body),
                Txt(ByStat ? $"{g.Count()}" : $"{g.Count(a => a.Installed)} installed", TextSize.Description, false, Muted));   // how many are here, not how many the app could know; said, so "0" above a Not found row reads right
            Grid.SetColumnSpan(cells[0], cols);   // the group title runs across the table
            for (var c = 1; c < cols; c++)
            {
                cells[c] = new Panel();
            }

            yield return new TableRow(cells, () =>
            {
                if (!_collapsed.Remove(key)) { _collapsed.Add(key); }
                Motion.Turn("apps:" + key);
                Fill();
            });
            if (open)
            {
                var opened = Motion.Turned("apps:" + key);   // its rows fade in as the group opens
                foreach (var a in g)
                {
                    yield return opened ? Row(a) with { Enter = true } : Row(a);
                }
            }
        }
    }

    private static string StatusName(Models.AppInfo a) => a.Installed ? "Installed" : "Not found";
    private string Key(Models.AppInfo a) => (ByCat ? a.Category : "") + "|" + (ByStat ? (a.Installed ? "0" : "1") : "");
    private IEnumerable<string> Keys(IEnumerable<Models.AppInfo> apps) => apps.Select(Key).Distinct();

    private static TextBlock Shown(int n, bool installed) => Txt(n == 0 && !installed ? "–" : n.ToString(), TextSize.Body, false, n == 0 ? Muted : Text);   // a zero is quiet, so the numbers that are there stand out

    /// <summary>A category as a name: "agent" → "Agent"; short words that are abbreviations in capitals ("cli" → "CLI", "ide" → "IDE").</summary>
    public static string Cap(string s) => s.Length == 0 ? s : _upper.Contains(s) ? s.ToUpperInvariant() : char.ToUpperInvariant(s[0]) + s[1..];

    private static readonly HashSet<string> _upper = new(["cli", "ide", "api", "sdk", "mcp", "lsp"], StringComparer.OrdinalIgnoreCase);

    /// <summary>Category as a filter label: "Agents", "Editors"; names without a plural stay as they are.</summary>
    internal static string Plural(string c) => c switch { "shared" or "custom" => Cap(c), "chat" => "Chat apps", _ => Cap(c) + "s" };
}
