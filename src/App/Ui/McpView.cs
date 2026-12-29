// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

using Avalonia.Controls;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>
/// Servers page (route Mcp): every MCP server (tools for the model) and LSP server (code intelligence for the agent) in the apps' config files and
/// plugins, at every level (<see cref="McpServers"/>, read with each scan), highest level first. The tool bar (<see cref="FilterBar{T}"/>) has the search
/// and App, Level, Type and Status menus; Status "Warning": servers that run an unpinned package or keep a key in plain text.
/// Test starts a server once, after a question, and lists its tools (<see cref="ServerTests"/>). The Usage tab (<c>.Uses</c>) shows how often each was called.
/// </summary>
internal partial class McpView(Ctx x)
{
    private string _query = "";
    private readonly HashSet<string> _offApps = [], _offLevels = [], _offProjects = [], _offTypes = [], _offStatus = [], _offTags = [];
    private FilterBar<McpServer>? _bar;
    private ContentControl _table = new();
    private TextBox? _box;
    /// <summary>The page was left: new controls for the next visit, so nothing here keeps the old page in memory (see <see cref="ItemBrowser.Leave"/>).</summary>
    public void Leave()
    {
        _table = new();
        _box = null;
        LeaveUses();
        _bar?.Leave();
    }

    private FilterBar<McpServer> Bar()
    {
        if (_bar != null)
        {
            return _bar;
        }

        _bar = new FilterBar<McpServer>(() => _query, Fill, () =>
        {
            _query = "";
            _box?.Text = "";
        });
        _bar.Add("filter.app", _offApps, s => s.Apps, x.AppName, vs => vs.OrderBy(x.AppName, StringComparer.OrdinalIgnoreCase));
        _bar.Add("filter.level", _offLevels, s => [s.Level], Levels.Name, vs => Levels.Order.Where(vs.Contains));
        ProjectField.Add(_bar, _offProjects, s => s.Project);
        _bar.Add("common.tag", _offTags, s => Tags.FilterValues(x.S.Tags, Tags.Key(s)), TagUi.Name, Tags.FilterOrder);
        _bar.Add("filter.type", _offTypes, s => [s.Kind]);
        _bar.Add("filter.status", _offStatus, s => [s.Warn ? "Warning" : "OK"], v => v == "OK" ? T.Get("status.ok") : T.Get("status.warning"), vs => vs.OrderByDescending(v => v == "OK"));
        _bar.Add("filter.used", _offUsed, s => [UseCells.UsedIn(UseOf(s), UseCells.From(x))], ItemNames.Used, vs => UseCells.UsedOrder.Where(vs.Contains), () => OnUsage);
        return _bar;
    }

    public Control Build()
    {
        var head = Head();
        head.Children.Add(PageIntro.Titled(T.Get("servers.title"), T.Get("servers.about.title"),
            ("MCP", T.Get("servers.about.mcp")),
            ("LSP", T.Get("servers.about.lsp")),
            (T.Get("servers.about.readOnly"), T.Get("servers.about.startedOnTest")),
            (T.Get("servers.about.secrets"), T.Get("servers.about.secrets.text"))));
        _box ??= SearchBox(T.Get("servers.search")).With(b => b.Text = _query).OnPause(t =>
        {
            _query = t.Trim();
            Fill();
        });
        return Page(head, UseTabs.Build(x, UsePage, FillBody));
    }

    private void Fill()
    {
        var words = _query.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var searched = x.S.Mcp.Where(s => words.All(w => Text(s).Contains(w, StringComparison.OrdinalIgnoreCase))).ToList();
        var shown = Bar().Apply(searched, x.S.Mcp)
            .OrderBy(s => s.Name, StringComparer.OrdinalIgnoreCase).ThenBy(AppName, StringComparer.OrdinalIgnoreCase).ThenBy(s => Levels.Rank(s.Level)).ToList();
        if (OnUsage)
        {
            FillUses(shown);
            return;
        }

        var notes = x.S.Mcp.Any(i => i.Note != null);   // no Note column when no row has one (decided over all rows, so it stays put while filtering)
        var rows = shown.Select(s => new TableRow(
        [
            TagUi.WithTags(Txt(s.Name, TextSize.Body, true), Tags.Of(x.S.Tags, Tags.Key(s))),
            s.Apps.Count == 1 ? ItemDetail.AppLink(x, s.Apps[0], s.Apps[0]) : Txt(AppName(s), TextSize.TableCell),
            Level(s.Level, s.Project != null ? $"{Levels.Name(s.Level)} · {Ctx.ProjectName(s.Project)}" : null, s.LevelLabel),
            Txt(s.Kind, TextSize.TableCell),
            Mono(s.What).With(t =>
            {
                t.MaxLines = 3;
                t.TextTrimming = Avalonia.Media.TextTrimming.CharacterEllipsis;
                ToolTip.SetTip(t, t.Text);
            }),   // a long command shows 3 lines; the whole command is in the tooltip and copies with a right-click
            .. (notes ? [Txt(T.Said(s.Note), TextSize.TableCell, false, s.Warn ? WarningKey : Muted)] : Array.Empty<Control>()),
            SourceCell.For(x, s.Plugin, s.Apps.FirstOrDefault() ?? "", s.File),
            ServerTestCell.Build(x, s),
            IconBtn("open", T.Get("common.openFile"), () => PathUtil.OpenFile(s.File))
        ], Menu: () => TagUi.Menu(x, Tags.Key(s), Fill)));
        _table.Content = TableSurface(Table.Build([Cols.Name(), Cols.App(), Cols.Level(), Cols.Fixed(T.Get("column.type"), Widths.ColLevel) with { Help = HeaderHelp.Servers },
            new Col(T.Get("column.runs"), "2.4*"), .. (notes ? [new Col(T.Get("column.note"), "1.5*")] : Array.Empty<Col>()), new Col(T.Get("column.source"), "2*"),
            Cols.Fixed(T.Get("serverTest.column"), Widths.ColButton), Cols.Action()], rows,
            x.S.Mcp.Count == 0 ? T.Get("servers.empty") : T.Get("common.noMatch")));
    }

    private string AppName(McpServer s) => string.Join(", ", s.Apps.Select(x.AppName));

    private string Text(McpServer s)
    {
        var tags = string.Join(' ', Tags.Of(x.S.Tags, Tags.Key(s)));
        return $"{s.Name} {s.Kind} {AppName(s)} {s.What} {s.File} {T.Said(s.Note)} {s.Level} {s.Project} {s.Plugin} {tags}";
    }
}
