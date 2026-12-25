// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>
/// Project page: for each app with a context rule, the instruction files it loads in this project, in order, when (at launch, on demand,
/// for matching files), their size and the running total against the app's limit, with warnings. Click a file to read it here; @imports are listed under it.
/// </summary>
internal partial class ContextSection(Ctx x)
{
    private string? _project, _start, _preview, _apps;   // _apps: the project's AI apps the cached reports are for
    private object? _scan;   // the scan the cached reports belong to: a rescan reads the files again
    private ContentControl _host = new();

    /// <summary>The page was left: new controls for the next visit, so nothing here keeps the old page in memory (see <see cref="ItemBrowser.Leave"/>).</summary>
    public void Leave() => _host = new();
    private List<(AppDefinitionRef App, ContextReport Report)>? _last;

    /// <param name="Model">The model the app used last (its newest log with usage), for the share of its context window.</param>
    private sealed record AppDefinitionRef(string Id, string Name, string? Logo, string Category, string? Model = null);

    /// <param name="chosen">The AI apps used in the project (<see cref="ProjectApps"/>): only theirs are listed.</param>
    public Control Build(string project, IReadOnlySet<string> chosen)
    {
        var key = string.Join(",", chosen.Order(StringComparer.Ordinal));
        if (_apps != key)
        {
            _apps = key;
            _last = null;
        }

        if (_project != project)
        {
            _project = project;
            _start = project;
            _preview = null;
            _last = null;
            _offApps.Clear();   // another project: every app again
        }
        if (!ReferenceEquals(_scan, x.S.Items))
        {
            _scan = x.S.Items;
            _last = null;
        }
        var apps = x.S.Defs.Where(d => ContextBudget.Find(d.Context) != null && chosen.Contains(d.Id) && x.ShownApps.Any(a => a.Id == d.Id))
            .Select(d => new AppDefinitionRef(d.Id, d.Name, d.Logo, d.Category)).ToList();
        if (apps.Count == 0)
        {
            return Section("brain_circuit", "Loaded into context", Txt(NoFormat(chosen), TextSize.Description, false, Muted));
        }

        string start = _start!, home = PathUtil.Home;
        if (_last != null)
        {
            _host.Content = Show(_last);
        }
        else
        {
            var projects = x.S.Projects.ToList();
            Busy.Into(_host, "Reading instruction files…", ct => apps.Select(a => (a with { Model = UsageStats.Supports(x.S.Def(a.Id)!) ? UsageStats.LastModel(LogReader.Find(x.S.Def(a.Id)!, projects, usage: true), ct) : null },
                ContextBudget.Find(x.S.Def(a.Id)!.Context)!.Read(project, start, home))).ToList(),
            r =>
            {
                _last = r;
                return Show(r);
            });
        }

        var pick = Btn(ContextBudget.Same(start, project) ? "Start in…" : "Start in: " + Path.GetRelativePath(project, start), () => { }, false, "folder_open");
        pick.Click += (_, _) => StartMenu(project, pick);
        ToolTip.SetTip(pick, "Which files load depends on the folder a session starts in: a folder with its own instruction files, or any folder inside the project.");
        var reset = ContextBudget.Same(start, project) ? null : IconBtn("dismiss", "Start in the project folder", () =>
        {
            _start = project;
            _last = null;
            x.Refresh();
        });
        var export = Btn("Export to AGENTS.md", () => Export(project), false, "document_edit");
        ToolTip.SetTip(export, "Combine the instruction files the apps load here into one AGENTS.md. You see it first; an existing AGENTS.md is backed up before it is replaced.");
        return Section("brain_circuit", "Loaded into context", _host.Free(), reset == null ? [export, pick] : [export, pick, reset]);
    }

    /// <summary>An app's files in load order (header, bar, findings, table) with how the app reads them at the right, then the clicked file.</summary>
    private StackPanel App(AppDefinitionRef app, ContextReport r)
    {
        var sp = new StackPanel { Spacing = Space.L };
        var page = new StackPanel { Spacing = Space.L, Children = { WithHow(sp, app, r) } };
        var launch = r.Files.Count(f => f.Load is LoadWhen.Always or LoadWhen.Imported);
        var total = r.Wanted;   // a chain Codex cuts shows as over the limit, not as exactly full
        var size = r.Limit != null && r.Files.Count > 0 ? "" : $"{total:N0} {r.Unit} · ";   // the bar says it
        sp.Children.Add(Row(AppName(app.Logo, app.Category, app.Name, Sizes.LogoS),
            Txt(r.Files.Count == 0 ? "No instruction files here" : $"{ReadableLog.Plural(launch, "file")} at launch · {size}≈{total / 4:N0} tokens{Share(total / 4, app.Model)}", TextSize.Description, false, Muted)));
        if (r.Limit is { } limit && r.Files.Count > 0)
        {
            sp.Children.Add(Bar(r, limit));
        }

        foreach (var f in r.Findings)
        {
            sp.Children.Add(Row(Icon(f.Warning ? "warning" : "info", IconSize.S).Themed(TextElement.ForegroundProperty, f.Warning ? WarningMark : Muted), Txt(f.Text, TextSize.Description)));
        }

        if (r.Files.Count == 0)
        {
            return page;
        }

        long running = 0;
        var rows = r.Files.Select(f =>
        {
            var counted = f.Counted && f.Load is LoadWhen.Always or LoadWhen.Imported;
            if (counted)
            {
                running += r.Wants(f);
            }

            var name = Txt(ShortPath(f.Path), TextSize.Badge, true).With(t =>
            {
                t.FontFamily = PathFont;
                if (f.Via != null) { t.Margin = new Thickness(Space.XL, 0, 0, 0); }
            });
            if (f.Via != null)
            {
                ToolTip.SetTip(name, "Imported by " + f.Via);
            }

            return new TableRow(
            [
                Order(r, f), name, Txt(Label(f.Load), TextSize.TableCell), Txt($"{(r.Unit == "bytes" ? f.Bytes : f.Chars):N0}", TextSize.TableCell), Txt($"{f.Tokens:N0}", TextSize.TableCell, false, Muted),
                Txt(counted ? $"{running:N0}" : "", TextSize.TableCell, false, counted && r.Limit is { } l ? LevelText(ContextUse.Of(running, l)) : Muted), Txt(f.Note ?? "", TextSize.TableCell, false, Muted)
            ], () =>
            {
                _preview = _preview == f.Path ? null : f.Path;
                if (_last != null) { _host.Content = Show(_last); }
            }, _preview == f.Path);
        }).ToList();
        sp.Children.Add(Table.Build([ new Col("#", "40"), new Col("File", "2.4*"), new Col("Loads", "1.1*"), new Col(r.Unit == "bytes" ? "Bytes" : "Characters", ".8*", true),
            new Col("≈Tokens", ".7*", true), new Col("Running total", ".9*", true), new Col("Note", "1.8*") ], rows));
        if (_preview != null && r.Files.Any(f => f.Path == _preview))
        {
            page.Children.Add(Preview(_preview, app, r));   // under the How panel too: the whole width
        }

        return page;
    }

    /// <summary>" · 0.4% of claude-opus-5-5's 1M window", or nothing when the model or its window is unknown.</summary>
    internal static string Share(long tokens, string? model) =>
        model != null && ModelCatalog.Info(model)?.ContextWindow is > 0 and var window
            ? $" · {100.0 * tokens / window:0.#}% of {model}'s {UsageCard.Fmt(window)} window"
            : "";

    /// <summary>Why the section is empty: no app is chosen, the chosen ones are hidden, or none of the shown ones has an instruction-file format AI Stackprint reads.</summary>
    private string NoFormat(IReadOnlySet<string> chosen)
    {
        var shown = chosen.Where(id => x.ShownApps.Any(a => a.Id == id)).Select(x.AppName).Order(StringComparer.OrdinalIgnoreCase).ToList();
        if (chosen.Count == 0)
        {
            return "No AI apps are chosen for this project. Use Change under the title.";
        }

        return shown.Count == 0
            ? "This project's AI apps are hidden in Settings › App visibility."
            : $"AI Stackprint does not know which instruction files {string.Join(", ", shown)} load{(shown.Count == 1 ? "s" : "")}, so it cannot show what goes into context.";
    }

    private static string Label(LoadWhen w) => w switch
    {
        LoadWhen.Always => "At launch",
        LoadWhen.Imported => "At launch (import)",
        LoadWhen.OnDemand => "On demand",
        LoadWhen.Conditional => "Matching files",
        LoadWhen.AgentDecides => "Agent decides",
        LoadWhen.Manual => "When mentioned",
        _ => "Ignored"
    };

    private string ShortPath(string path) =>
        _project != null && ContextBudget.Inside(path, _project) ? Path.GetRelativePath(_project, path)
        : ContextBudget.Inside(path, PathUtil.Home) ? "~" + Path.DirectorySeparatorChar + Path.GetRelativePath(PathUtil.Home, path) : path;
}
