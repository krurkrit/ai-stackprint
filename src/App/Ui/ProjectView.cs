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
/// so no tab is a long page: Overview (its usage and git repository, how full each app's instruction limit is, checks of its AI files), Sessions, Instructions (what each app loads into context, in
/// order, and how it reads it), Memory (Claude Code's notes about the project), Skills (the same list as the Skills page: filters,
/// bottom panel), Commands and agents, Files (instruction and settings files, Claude Code's settings, AI folders), Servers and hooks.
/// </summary>
internal partial class ProjectView(Ctx x, Action<string> removeProject, Action<string> relocateProject)
{
    private static readonly string[] _order = Levels.Order;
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
        _use = null;   // its sessions are read again on the next visit: the logs grow meanwhile
    }

    public Control Build(string project)
    {
        if (_project != project)
        {
            _project = project;
            _browser.Reset();
            ResetSessions();
            _note = null;
            _plan = null;
            _effortOff.Clear();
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
        if (x.Item != null)
        {
            return _browser.Build([], skills, "Project:" + project);   // a skill's page, opened from the Skills tab
        }

        (string Name, string Header)[] tabs = [("Overview", T.Get("project.tab.overview")), ("Sessions", T.Get("projects.column.sessions")), ("Instructions", T.Get("project.tab.instructions")), .. MemoryTab(project, chosen), ("Skills", T.Get("app.skills", ("count", skills.Count))),
            ("Commands", T.Get("project.tab.commands", ("number", parts))), ("Files", T.Get("project.tab.files", ("number", files))), ("Servers", T.Get("project.tab.servers"))];
        var tab = Math.Max(0, Array.FindIndex(tabs, t => t.Name == x.S.State.ProjectTab));
        var strip = TabStrip(tab, tabs);
        CountSessions((TabItem)strip.Items[1]!, project, chosen);
        var top = new List<Control> { Head(project), Apps(project, chosen), strip };
        switch (tabs[tab].Name)
        {
            case "Sessions":
                top.Add(Sessions(project, chosen));
                break;
            case "Skills":
                var named = chosen.Where(id => x.S.Def(id) != null).ToList();   // the apps the header shows
                _browser.HideApp = named.Count == 1 && skills.All(s => s.App == named[0]);
                return _browser.Build(top, skills, "Project:" + project);   // the list's page: its tool bar and table under the tabs
            case "Commands":
                top.Add(AiFoldersSection.Parts(all));
                break;
            case "Files":
                top.Add(Configs(all));
                if (chosen.Contains(ClaudeCode))
                {
                    top.Add(_claude.Build(project));
                }

                top.Add(EffortSettingsCard.Build(x, null, chosen, project));
                top.Add(AiFoldersSection.Folders(x, project, chosen));
                break;
            case "Servers":
                top.Add(_checks.Build(project, chosen, programs: true));
                break;
            case "Memory":
                top.Add(Memory(project));
                top.Add(Plans(project, chosen));
                break;
            case "Instructions":
                top.Add(_context.Build(project, chosen));
                break;
            default:
                top.Add(UsageAndGit(project, chosen));
                top.Add(Efforts(project, chosen));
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
        tags = Btn(T.Get("tags.menu"), () => TagUi.ButtonMenu(x, Tags.ProjectKey(project), () => x.Go("Project:" + project)).Open(tags!), false, "tag");
        var actions = Row(Btn(T.Get("library.addSkill"), () => AppActions.AddSkillPickApp(x, project), true, "add"),
            Btn(T.Get("common.openFolder"), () => PathUtil.OpenFolder(project), false, "folder_open"), tags,
            DangerBtn(T.Get("project.removeFromList"), () => removeProject(project), "delete"));   // asks first; only drops the folder from the list
        actions.VerticalAlignment = VerticalAlignment.Top;
        var title = new StackPanel
        {
            Spacing = Space.S,
            Children = { H1(T.Get("projects.title"), "Projects", Ctx.ProjectName(project)), Mono(project) }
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
        row.Children.Add(Txt(T.Get("project.apps"), TextSize.Description, false, Muted).With(t => t.VerticalAlignment = VerticalAlignment.Center));
        foreach (var d in chosen.Select(x.S.Def).OfType<AppDefinition>().OrderBy(d => d.Name, StringComparer.OrdinalIgnoreCase))   // a hidden or removed app is left out
        {
            var id = d.Id;
            row.Children.Add(AppName(d.Logo, d.Category, d.Name, Sizes.LogoS).With(n =>
            {
                n.VerticalAlignment = VerticalAlignment.Center;
                if (x.Info(id)?.Installed != true)
                {
                    n.Opacity = Sizes.Dimmed;
                    ToolTip.SetTip(n, T.Get("apps.checklist.notFound"));
                }
            }));
        }

        row.Children.Add(Btn(T.Get("project.apps.change"), () => x.ChooseProjectApps(project), false, "edit").With(b => b.MinHeight = Sizes.CompactControl));
        return row;
    }

    /// <summary>The tabs, as a strip: each one builds its own page (the Skills one is the list's page, with its bottom panel).</summary>
    private TabControl TabStrip(int selected, (string Name, string Header)[] shown)
    {
        var tabs = new TabControl
        {
            ItemsSource = shown.Select(t => new TabItem { Header = t.Header }).ToArray(),
            SelectedIndex = selected,
            Padding = new Avalonia.Thickness(0)   // a strip: no room for content under it (each tab is the page below)
        };
        tabs.SelectionChanged += (_, e) =>
        {
            if (e.Source != tabs || tabs.SelectedIndex < 0)
            {
                return;
            }

            x.S.State.ProjectTab = shown[tabs.SelectedIndex].Name;
            StateStore.Save(x.S.State);
            Avalonia.Threading.Dispatcher.UIThread.Post(() => x.Refresh());   // after the click: the page is rebuilt with this tab
        };
        return tabs;
    }

    private Control Missing(string project)
    {
        var text = new StackPanel
        {
            Spacing = Space.L,
            Children =
            {
                Txt(T.Get("project.missing.text", ("path", project)), TextSize.Body),
                Row(Btn(T.Get("project.missing.choose"), () => relocateProject(project), true, "folder_open"), DangerBtn(T.Get("project.removeFromList"), () => removeProject(project), "delete"))
            }
        };
        var title = new StackPanel
        {
            Spacing = Space.S,
            Children = { H1(T.Get("projects.title"), "Projects", Ctx.ProjectName(project)), Mono(project) }
        };
        return Page(Row(IconTile("folder", Sizes.LogoXL), title), Section("warning", T.Get("project.missing.title"), text));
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
                    Txt(ItemNames.Config(i.Description), TextSize.TableCell), HoldsCell.For(x, i),
                    IconBtn("open", T.Get("common.openFile"), () => PathUtil.OpenFile(i.Path))
                ]);
            });
        var cols = new[] { Cols.Path(), Cols.App(T.Get("project.files.readBy")), Cols.Level(), Cols.Type(), new Col(T.Get("app.column.holds"), "1.6*"), Cols.Action() };
        return Section("document", T.Get("project.files.title"), Table.Build(cols, rows, T.Get("project.files.none")));
    }
}
