// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using AiStackprint.Services;

using Avalonia.Controls;
using Avalonia.Layout;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>
/// Everything that applies inside one project folder, for the AI apps used there (<see cref="ProjectApps"/>, shown under the title with Change), in tabs
/// so no tab is a long page: Overview (how full each app's instruction limit is, checks of its AI files), Instructions (what each app loads into context, in
/// order, and how it reads it), Skills (the same list as the Skills page: filters,
/// bottom panel), Commands and agents, Files (instruction and settings files, Claude Code's settings, AI folders), Servers and hooks.
/// </summary>
internal partial class ProjectView(Ctx x, Action<string> removeProject, Action<string> relocateProject)
{
    private static readonly string[] _order = Levels.Order;
    internal static readonly string[] Tabs = ["Overview", "Instructions", "Skills", "Commands", "Files", "Servers"];   // UiState.ProjectTab: the tab every project opens on
    private readonly ItemBrowser _browser = new(x, "Skill");
    private readonly ContextSection _context = new(x);
    private readonly ProjectChecksSection _checks = new(x);
    private readonly ClaudeSettingsSection _claude = new(x);
    private string? _project;   // project the list state belongs to: reset when another opens

    /// <summary>Rows that take effect in <paramref name="project"/>: rows from that project, or rows not tied to any project.</summary>
    private static bool Applies(Item i, string project) => i.Project == project || (i.Project == null && !Scanner.InProject(i.Level));

    /// <summary>The page was left: see <see cref="ItemBrowser.Leave"/>.</summary>
    public void Leave()
    {
        _browser.Leave();
        _context.Leave();
        _checks.Leave();
    }

    public Control Build(string project)
    {
        if (_project != project)
        {
            _project = project;
            _browser.Reset();
        }
        if (!Directory.Exists(project))
        {
            return Missing(project);   // reached from search or Back after the folder was moved or deleted
        }

        var chosen = ProjectApps.For(x.S, project);
        var all = x.S.Items.Where(i => Applies(i, project) && ProjectApps.Uses(chosen, i.App, x.S)).ToList();
        var skills = all.Where(i => i.Kind == "Skill").ToList();
        var parts = all.Count(i => i.Kind is "Command" or "Agent");
        var files = all.Where(i => i.Kind == "Config").Select(i => i.Path).Distinct().Count();
        var tab = Array.IndexOf(Tabs, x.S.State.ProjectTab) is var at and >= 0 ? at : 0;
        var top = new List<Control> { Head(project), Apps(project, chosen), TabStrip(tab, ["Overview", "Instructions", $"Skills · {skills.Count}", $"Commands and agents · {parts}", $"Files · {files}", "Servers and hooks"]) };
        switch (Tabs[tab])
        {
            case "Skills":
                top.Add(LevelCounts(skills));
                return _browser.Build(top, skills);   // the list's page: its tool bar, table and bottom panel under the tabs
            case "Commands":
                top.Add(AiFoldersSection.Parts(all));
                break;
            case "Files":
                top.Add(Configs(all));
                if (chosen.Contains("claude-code"))
                {
                    top.Add(_claude.Build(project));
                }

                top.Add(AiFoldersSection.Folders(x, project, chosen));
                break;
            case "Servers":
                top.Add(_checks.Build(project, chosen, programs: true));
                break;
            case "Instructions":
                top.Add(_context.Build(project, chosen));
                break;
            default:
                top.Add(Limits(project, chosen));
                top.Add(Lines(project, chosen));
                top.Add(_checks.Build(project, chosen, programs: false));
                break;
        }

        return Page([.. top]);
    }

    private DockPanel Head(string project)
    {
        Button? tags = null;
        tags = Btn("Tags", () => TagUi.ButtonMenu(x, Tags.ProjectKey(project), () => x.Go("Project:" + project)).Open(tags!), false, "tag");
        var actions = Row(Btn("Add skill", () => AppActions.AddSkillPickApp(x, project), true, "add"),
            Btn("Open folder", () => PathUtil.OpenFolder(project), false, "folder_open"), tags,
            DangerBtn("Remove from list", () => removeProject(project), "delete"));   // asks first; only drops the folder from the list
        actions.VerticalAlignment = VerticalAlignment.Top;
        var title = new StackPanel
        {
            Spacing = Space.S,
            Children = { H1("Projects", null, Ctx.ProjectName(project)), Mono(project) }
        };
        if (TagUi.Labels(Tags.Of(x.S.Tags, Tags.ProjectKey(project))) is { } labels)
        {
            title.Children.Add(labels);
        }
        var head = new DockPanel();
        DockPanel.SetDock(actions, Dock.Right);
        head.Children.Add(actions);
        head.Children.Add(Row(IconTile("folder", Sizes.LogoXL), title));
        return head;
    }

    /// <summary>"AI apps: (Claude Code) (Codex CLI)  Change": the apps this page is for.</summary>
    private WrapPanel Apps(string project, IReadOnlySet<string> chosen)
    {
        var row = new WrapPanel { ItemSpacing = Space.L, LineSpacing = Space.S };
        row.Children.Add(Txt("AI apps", TextSize.Description, false, Muted).With(t => t.VerticalAlignment = VerticalAlignment.Center));
        foreach (var d in chosen.Select(x.S.Def).OfType<AppDefinition>().OrderBy(d => d.Name, StringComparer.OrdinalIgnoreCase))   // a hidden or removed app is left out
        {
            var id = d.Id;
            row.Children.Add(AppName(d.Logo, d.Category, d.Name, Sizes.LogoS).With(n =>
            {
                n.VerticalAlignment = VerticalAlignment.Center;
                if (x.Info(id)?.Installed != true)
                {
                    n.Opacity = Sizes.Dimmed;
                    ToolTip.SetTip(n, "Not found on this computer");
                }
            }));
        }

        row.Children.Add(Btn("Change", () => x.ChooseProjectApps(project), false, "edit").With(b => b.MinHeight = Sizes.CompactControl));
        return row;
    }

    /// <summary>The tabs, as a strip: each one builds its own page (the Skills one is the list's page, with its bottom panel).</summary>
    private TabControl TabStrip(int selected, string[] headers)
    {
        var tabs = new TabControl
        {
            ItemsSource = headers.Select(h => new TabItem { Header = h }).ToArray(),
            SelectedIndex = selected,
            Padding = new Avalonia.Thickness(0)   // a strip: no room for content under it (each tab is the page below)
        };
        tabs.SelectionChanged += (_, e) =>
        {
            if (e.Source != tabs || tabs.SelectedIndex < 0)
            {
                return;
            }

            x.S.State.ProjectTab = Tabs[tabs.SelectedIndex];
            StateStore.Save(x.S.State);
            Avalonia.Threading.Dispatcher.UIThread.Post(() => x.Refresh());   // after the click: the page is rebuilt with this tab
        };
        return tabs;
    }

    /// <summary>"System skills 0  Local skills 0  Project skills 3  User skills 12", with the levels' ⓘ.</summary>
    private static WrapPanel LevelCounts(List<Item> skills)
    {
        var summary = new WrapPanel
        {
            ItemSpacing = Space.S,
            Children = { Levels.InfoButton().With(b => b.VerticalAlignment = VerticalAlignment.Center) }
        };
        foreach (var l in _order)
        {
            summary.Children.Add(Chip($"{l} skills {skills.Count(s => s.Level == l)}", quiet: skills.All(s => s.Level != l)).With(c => c.VerticalAlignment = VerticalAlignment.Center));
        }

        return summary;
    }

    private Control Missing(string project)
    {
        var text = new StackPanel
        {
            Spacing = Space.L,
            Children =
            {
                Txt($"This folder no longer exists: {project}. If the project moved, choose its new location; it keeps its place in the list.", TextSize.Body),
                Row(Btn("Choose new location", () => relocateProject(project), true, "folder_open"), DangerBtn("Remove from list", () => removeProject(project), "delete"))
            }
        };
        var title = new StackPanel
        {
            Spacing = Space.S,
            Children = { H1("Projects", null, Ctx.ProjectName(project)), Mono(project) }
        };
        return Page(Row(IconTile("folder", Sizes.LogoXL), title), Section("warning", "Folder not found", text));
    }

    /// <summary>Instruction/settings files read in this project, one row per file with every app that reads it.</summary>
    private Border Configs(List<Item> all)
    {
        var rows = all.Where(i => i.Kind == "Config").GroupBy(i => i.Path)
            .OrderBy(g => g.First().Name, StringComparer.OrdinalIgnoreCase).ThenBy(g => Array.IndexOf(_order, g.First().Level))
            .Select(g =>
            {
                var i = g.First();
                return new TableRow(
                [
                    ItemBrowser.PathCell(i.Path), Txt(string.Join(", ", g.Select(c => c.Source).Distinct()), TextSize.TableCell), AppDetailView.LevelCell(i),
                    Txt(i.Description, TextSize.TableCell), HoldsCell.For(x, i),
                    IconBtn("open", "Open file", () => PathUtil.OpenFile(i.Path))
                ]);
            });
        var cols = new[] { Cols.Path(), Cols.App("Read by"), Cols.Level(), Cols.Type(), new Col("Holds", "1.6*"), Cols.Action() };
        return Section("document", "Instructions & settings", Table.Build(cols, rows, "No instruction or settings files apply."));
    }
}
