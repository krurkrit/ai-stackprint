// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

using Avalonia.Controls;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>
/// Hooks page: every hook (a command or prompt an app runs on an event) in the apps' settings and hook files and in plugins, at every level
/// (<see cref="Hooks"/>, read with each scan), highest level first. The tool bar (<see cref="FilterBar{T}"/>) has the search and App, Level, Event and
/// Status menus; Status "Warning": hooks that run a missing script or download and run code in one step.
/// The Usage tab (<c>.Uses</c>) shows how often each ran and failed.
/// </summary>
internal partial class HooksView(Ctx x)
{
    private string _query = "";
    private readonly HashSet<string> _offApps = [], _offLevels = [], _offProjects = [], _offEvents = [], _offStatus = [];
    private FilterBar<Hook>? _bar;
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

    private FilterBar<Hook> Bar()
    {
        if (_bar != null)
        {
            return _bar;
        }

        _bar = new FilterBar<Hook>(() => _query, Fill, () =>
        {
            _query = "";
            _box?.Text = "";
        });
        _bar.Add("filter.app", _offApps, h => h.Apps, x.AppName, vs => vs.OrderBy(x.AppName, StringComparer.OrdinalIgnoreCase));
        _bar.Add("filter.level", _offLevels, h => [h.Level], Levels.Name, vs => Levels.Order.Where(vs.Contains));
        ProjectField.Add(_bar, _offProjects, h => h.Project);
        _bar.Add("filter.event", _offEvents, h => [h.EventLabel]);
        _bar.Add("filter.status", _offStatus, h => [h.Warn ? "Warning" : "OK"], v => v == "OK" ? T.Get("status.ok") : T.Get("status.warning"), vs => vs.OrderByDescending(v => v == "OK"));
        return _bar;
    }

    public Control Build()
    {
        var head = Head();
        head.Children.Add(PageIntro.Titled(T.Get("hooks.title"), T.Get("hooks.about.title"),
            (T.Get("column.runs"), T.Get("hooks.about.runs")),
            (T.Get("hooks.about.when"), T.Get("hooks.about.when.text")),
            (T.Get("hooks.column.matcher"), T.Get("hooks.about.matcher.text")),
            (T.Get("hooks.about.secrets"), T.Get("hooks.about.secrets.text")),
            (T.Get("hooks.about.bestEffort"), T.Get("hooks.about.bestEffort.text"))));
        _box ??= SearchBox(T.Get("hooks.search")).With(b => b.Text = _query).OnPause(t =>
        {
            _query = t.Trim();
            Fill();
        });
        return Page(head, UseTabs.Build(x, UsePage, FillBody));
    }

    private void Fill()
    {
        var words = _query.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var searched = x.S.Hooks.Where(h => words.All(w => Text(h).Contains(w, StringComparison.OrdinalIgnoreCase))).ToList();
        var shown = Bar().Apply(searched, x.S.Hooks)
            .OrderBy(h => h.EventLabel, StringComparer.OrdinalIgnoreCase).ThenBy(AppName, StringComparer.OrdinalIgnoreCase).ThenBy(h => Levels.Rank(h.Level)).ToList();
        if (OnUsage)
        {
            FillUses(shown);
            return;
        }

        var notes = x.S.Hooks.Any(i => i.Note != null);   // no Note column when no row has one (decided over all rows, so it stays put while filtering)
        var rows = shown.Select(h => new TableRow(
        [
            Txt(h.EventLabel, TextSize.Body, true),
            h.Apps.Count == 1 ? ItemDetail.AppLink(x, h.Apps[0], h.Apps[0]) : Txt(AppName(h), TextSize.TableCell),
            Level(h.Level, h.Project != null ? $"{Levels.Name(h.Level)} · {Ctx.ProjectName(h.Project)}" : null, h.LevelLabel),
            h.Matcher is { Length: > 0 } m && m != "*" ? Mono(m) : Txt(T.Get("hooks.everyTool"), TextSize.TableCell, false, Muted),
            (h.Type == "command" ? Mono(h.What) : Txt(h.What, TextSize.TableCell)).With(t =>
            {
                t.MaxLines = 3;
                t.TextTrimming = Avalonia.Media.TextTrimming.CharacterEllipsis;
                ToolTip.SetTip(t, t.Text);
            }),
            .. (notes ? [Txt(T.Said(h.Note), TextSize.TableCell, false, h.Warn ? WarningKey : Muted)] : Array.Empty<Control>()),
            SourceCell.For(x, h.Plugin, h.Apps.FirstOrDefault() ?? "", h.File),
            IconBtn("open", T.Get("common.openFile"), () => PathUtil.OpenFile(h.File))
        ]));
        _table.Content = TableSurface(Table.Build([Cols.Name(T.Get("hooks.column.event")) with { HelpOpen = () => _ = Dialogs.HookEvents(x.Owner, x.S.Hooks) },Cols.App(), Cols.Level(), Cols.Type(T.Get("hooks.column.matcher")),
            new Col(T.Get("column.runs"), "2.4*"), .. (notes ? [new Col(T.Get("column.note"), "1.5*")] : Array.Empty<Col>()), new Col(T.Get("column.source"), "2*"), Cols.Action()], rows,
            x.S.Hooks.Count == 0 ? T.Get("hooks.empty") : T.Get("common.noMatch")));
    }

    private string AppName(Hook h) => string.Join(", ", h.Apps.Select(x.AppName));

    private string Text(Hook h) => $"{h.Event} {h.Matcher} {AppName(h)} {h.What} {h.File} {T.Said(h.Note)} {h.Level} {h.Project} {h.Plugin}";
}
