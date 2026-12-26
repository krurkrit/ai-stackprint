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
/// </summary>
internal class McpView(Ctx x)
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
        _bar.Add("common.tag", _offTags, s => Tags.FilterValues(x.S.Tags, Tags.Key(s)), order: Tags.FilterOrder);
        _bar.Add("filter.type", _offTypes, s => [s.Kind]);
        _bar.Add("filter.status", _offStatus, s => [s.Warn ? "Warning" : "OK"], order: vs => vs.OrderByDescending(v => v == "OK"));
        return _bar;
    }

    public Control Build()
    {
        var head = Head();
        head.Children.Add(PageIntro.Titled("Servers", "About servers",
            ("MCP", "An MCP server gives the model tools: a program an app starts with your rights, or a URL it connects to."),
            ("LSP", "An LSP server gives the agent code intelligence. Most come from plugins."),
            ("Read only", "Listed from every app's config files, at every level. Servers are never started or asked for their tools."),
            ("Secrets", "Secret values are hidden; only where they are is shown.")));
        _box ??= SearchBox("Search name, app, command, plugin or file").With(b => b.Text = _query).OnPause(t =>
        {
            _query = t.Trim();
            Fill();
        });
        var bar = Bar().Build(_box);
        Fill();
        return Page(head, bar, _table.Free());
    }

    private void Fill()
    {
        var words = _query.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var searched = x.S.Mcp.Where(s => words.All(w => Text(s).Contains(w, StringComparison.OrdinalIgnoreCase))).ToList();
        var shown = Bar().Apply(searched, x.S.Mcp)
            .OrderBy(s => s.Name, StringComparer.OrdinalIgnoreCase).ThenBy(AppName, StringComparer.OrdinalIgnoreCase).ThenBy(s => Levels.Rank(s.Level)).ToList();
        var notes = x.S.Mcp.Any(i => !string.IsNullOrEmpty(i.Note));   // no Note column when no row has one (decided over all rows, so it stays put while filtering)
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
            .. (notes ? [Txt(s.Note ?? "", TextSize.TableCell, false, s.Warn ? WarningKey : Muted)] : Array.Empty<Control>()),
            SourceCell.For(x, s.Plugin, s.Apps.FirstOrDefault() ?? "", s.File),
            IconBtn("open", "Open file", () => PathUtil.OpenFile(s.File))
        ], Menu: () => TagUi.Menu(x, Tags.Key(s), Fill)));
        _table.Content = TableSurface(Table.Build([Cols.Name(), Cols.App(), Cols.Level(), Cols.Type(help: HeaderHelp.Servers),
            new Col("Runs", "2.4*"), .. (notes ? [new Col("Note", "1.5*")] : Array.Empty<Col>()), new Col("Source", "2*"), Cols.Action()], rows,
            x.S.Mcp.Count == 0 ? "No MCP or LSP servers in the apps' config files or plugins." : "Nothing matches. Clear the search or filters."));
    }

    private string AppName(McpServer s) => string.Join(", ", s.Apps.Select(x.AppName));

    private string Text(McpServer s) => $"{s.Name} {s.Kind} {AppName(s)} {s.What} {s.File} {s.Note} {s.Level} {s.Project} {s.Plugin} {string.Join(" ", Tags.Of(x.S.Tags, Tags.Key(s)))}";
}
