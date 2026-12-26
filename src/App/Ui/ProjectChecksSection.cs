// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

using Avalonia.Controls;
using Avalonia.Controls.Documents;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>
/// Project page: checks of the project's AI files (<see cref="ProjectChecks"/>: rules that never load, text loaded twice, broken links,
/// secrets in config files, settings that skip prompts) and the MCP servers and hooks its config files start. Read in the background once per scan.
/// </summary>
internal class ProjectChecksSection(Ctx x)
{
    private string? _project, _apps;
    private object? _scan;
    private ProjectCheck? _last;
    private ContentControl _host = new();

    /// <summary>The page was left: new controls for the next visit, so nothing here keeps the old page in memory (see <see cref="ItemBrowser.Leave"/>).</summary>
    public void Leave() => _host = new();

    /// <param name="chosen">The AI apps used in the project: only their files are checked.</param>
    /// <param name="programs">The MCP servers and hooks its config files start (the Servers and hooks tab), instead of the findings.</param>
    public Control Build(string project, IReadOnlySet<string> chosen, bool programs)
    {
        var key = string.Join(",", chosen.Order(StringComparer.Ordinal));
        if (_project != project || _apps != key || !ReferenceEquals(_scan, x.S.Items))
        {
            _project = project;
            _apps = key;
            _scan = x.S.Items;
            _last = null;
        }
        if (_last != null)
        {
            _host.Content = programs ? Programs(_last) : Show(_last);
        }
        else
        {
            var defs = x.S.Defs.Where(d => ProjectApps.Uses(chosen, d.Id, x.S) && x.ShownApps.Any(a => a.Id == d.Id)).ToList();
            Busy.Into(_host, T.Get("checks.checking"), _ => ProjectChecks.Run(project, project, defs, PathUtil.Home), r =>
            {
                _last = r;
                return programs ? Programs(r) : Show(r);
            });
        }

        return programs ? Section("server", T.Get("checks.programs.title"), _host.Free()) : Section("warning", T.Get("item.checks"), _host.Free());
    }

    private StackPanel Show(ProjectCheck r)
    {
        var sp = new StackPanel { Spacing = Space.L };
        var issues = r.Issues.OrderByDescending(i => i.Finding.Warning).ThenBy(i => i.File, StringComparer.OrdinalIgnoreCase).ToList();
        var warn = issues.Count(i => i.Finding.Warning);
        sp.Children.Add(Txt(issues.Count == 0 ? T.Get("checks.none")
            : T.Get("checks.found", ("warnings", T.Get("checks.warnings", ("count", warn))), ("suggestions", T.Get("checks.suggestions", ("count", issues.Count - warn)))), TextSize.Description, false, Muted));
        if (issues.Count > 0)
        {
            var rows = issues.Select(i => new TableRow(
            [
                Icon(i.Finding.Warning ? "warning" : "info", IconSize.S).Themed(TextElement.ForegroundProperty, i.Finding.Warning ? WarningMark : Muted),
                Txt(T.Get(i.Finding.Text), TextSize.TableCell), Txt(string.Join(", ", i.Apps.Select(a => x.S.Def(a)?.Name ?? a)), TextSize.TableCell, false, Muted),
                i.File is { } f ? IconBtn("open", T.Get("common.openFile"), () => PathUtil.OpenFile(f)) : new Panel()
            ]));
            sp.Children.Add(Table.Build([new Col("", "24"), new Col(T.Get("health.column.finding"), "5*"), Cols.App(T.Get("apps.title")), Cols.Action()], rows));
        }

        if (r.Ignores.Count > 0)
        {
            sp.Children.Add(Title(T.Get("checks.ignore.title", ("number", r.Ignores.Count)), TextSize.Subtitle));
            sp.Children.Add(Txt(T.Get("checks.ignore.text"), TextSize.Description, false, Muted));
            var ignored = r.Ignores.Select(i => new TableRow(
            [
                Mono(ProjectChecks.Rel(_project!, i.File)), Txt(string.Join(", ", i.Apps.Select(a => x.S.Def(a)?.Name ?? a)), TextSize.TableCell, false, Muted),
                Txt(T.Get("common.filesOf", ("shown", i.Hidden), ("total", i.Total)), TextSize.TableCell), IconBtn("open", T.Get("common.openFile"), () => PathUtil.OpenFile(i.File))
            ]));
            sp.Children.Add(Table.Build([Cols.Name(T.Get("column.file")), Cols.App(), new Col(T.Get("checks.ignore.hides"), "1.4*"), Cols.Action()], ignored));
        }

        return sp;
    }

    private static string KindName(string kind) => kind switch
    {
        "MCP server" => T.Get("kind.mcp"),
        "LSP server" => T.Get("kind.lsp"),
        _ => T.Get("kind.hook")
    };

    /// <summary>The MCP servers and hooks the project's config files start.</summary>
    private StackPanel Programs(ProjectCheck r)
    {
        var sp = new StackPanel { Spacing = Space.L };
        sp.Children.Add(Txt(T.Get("checks.programs.text"), TextSize.Description, false, Muted));
        var programs = r.Programs.Select(p => new TableRow(
        [
            Txt(p.Name, TextSize.Body, true), Txt(KindName(p.Kind), TextSize.TableCell), Mono(p.What), Mono(ProjectChecks.Rel(_project!, p.File)),
            Txt(T.Said(p.Note), TextSize.TableCell, false, p.NotPinned ? WarningKey : Muted),
            IconBtn("open", T.Get("common.openFile"), () => PathUtil.OpenFile(p.File))
        ]));
        sp.Children.Add(Table.Build([Cols.Name(T.Get("column.name"), "1.2*"), Cols.Type(), new Col(T.Get("column.runs"), "3*"), new Col(T.Get("column.file"), "1.4*"), new Col(T.Get("column.note"), "1.6*"), Cols.Action()],
            programs, T.Get("checks.programs.none")));
        return sp;
    }
}
