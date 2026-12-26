// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using AiStackprint.Services;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Layout;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>One app: status, instruction/settings files with preview, plugins and skills with add/remove; or, opened from Usage, its limits and usage.</summary>
internal partial class AppDetailView(Ctx x)
{
    private string? _preview;   // config file shown in the viewer/editor (click a row)
    private readonly UsageCard.Prefs _usage = new();
    private SkillFilter? _skillFilter;
    private Action _skillFill = () => { };   // the Skills section's Fill this visit
    private TextBox? _skillSearch;
    private string? _skillsApp;   // app the skill filters belong to: reset when another app opens
    private string _skillQuery = "";

    /// <summary>
    /// The page of <paramref name="appId"/>: from Apps (<c>App:&lt;id&gt;</c>) its files, plugins and skills (no usage: that is on the Usage page);
    /// from Usage (<c>Usage:&lt;id&gt;</c>) only its limits and usage (<see cref="UsagePage"/>).
    /// </summary>
    public Control Build(string appId, string parent = "Apps")
    {
        if ((x.S.Def(appId) ?? x.S.Def(LimitAccounts.AppOf(appId))) is not { } d)   // an account just removed: the app's own page
        {
            return Page(Txt("This app is hidden or no longer defined.", TextSize.Body, false, Muted));
        }

        if (parent == "Usage")
        {
            return UsagePage(d);
        }

        (d, var accounts) = Pick(d);
        var info = x.Info(d.Id);
        var items = x.S.Items.Where(i => Shows(i, accounts)).ToList();
        var page = Page(Header(d, info, parent, accounts), Configs(d, items), Plugins(d, items), Skills(d, items));
        if (page.Content is Panel panel)
        {
            var at = 2;   // after the config files: where the app gets its credentials, then which providers it uses
            if (Keys(d) is { } keys)
            {
                panel.Children.Insert(at++, keys);
            }
            panel.Children.Insert(Math.Min(at++, panel.Children.Count), Provider(d));
            if (d.Context is "claude" or "codex")
            {
                panel.Children.Insert(Math.Min(at, panel.Children.Count), EffortSettingsCard.Build(x, d.Id, new HashSet<string>(), null));
            }
            if (AccountsCard.Build(x, d, accounts) is { } card)
            {
                panel.Children.Insert(1, card);   // last, so the places above need not count it
            }
        }

        return page;
    }

    public static string LevelLabel(Item i) => i.Level is "Project" or "Local" && i.Project != null ? $"{i.Level} · {Ctx.ProjectName(i.Project)}" : i.Account != null ? $"{i.Level} · {i.Account}" : i.Level;
    /// <summary>The level, and under it the project or the account it belongs to (a narrow column would cut "Project · name" to "Project · …").</summary>
    public static Control LevelCell(Item i)
    {
        var level = Level(i.Level, i.Level, i.LevelLabel);
        if (LevelLabel(i) == i.Level)
        {
            return level;
        }

        var project = Txt(LevelLabel(i)[(i.Level.Length + " · ".Length)..], TextSize.Description, false, Muted).With(t =>
        {
            t.TextWrapping = Avalonia.Media.TextWrapping.NoWrap;
            t.TextTrimming = Avalonia.Media.TextTrimming.CharacterEllipsis;
            ToolTip.SetTip(t, LevelLabel(i));
        });
        return new StackPanel { VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center, Children = { level, project } };
    }

    /// <summary>Where a skill came from: its plugin, the app itself (bundled) or a skills folder.</summary>
    public static string From(Item i) => SkillMatch.From(i);

    /// <summary>Who can start a skill, from its SKILL.md front matter.</summary>
    public static Control InvokeCell(Item i)
    {
        var label = SkillMatch.Label(i);
        var tip = label switch
        {
            "User only" => "disable-model-invocation: true — runs only when you invoke it (e.g. /name)",
            "Agent only" => "user-invocable: false — the agent loads it when relevant; hidden from your command list",
            _ => "The agent loads it when relevant, and you can invoke it yourself"
        };
        return Txt(label, TextSize.Description).With(t => ToolTip.SetTip(t, tip));
    }

    private StackPanel Header(AppDefinition d, AppInfo? info, string parent, List<AppDefinition> accounts)
    {
        var installed = info?.Installed == true;
        var chips = (StackPanel)Row(Chip(AppsView.Cap(d.Category)),
            installed ? Status("Installed") : Chip("Not found", BorderKey));
        if (d.Origin == AppOrigin.Custom)
        {
            chips.Children.Add(Chip("Custom app"));
        }

        var title = new StackPanel
        {
            Spacing = Space.M,
            VerticalAlignment = VerticalAlignment.Center,
            Children = { H1(parent, parent, d.Name), chips }
        };

        var actions = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = Space.M,
            VerticalAlignment = VerticalAlignment.Top
        };
        if (accounts.Count > 0)
        {
            actions.Children.Add(AccountPick(d, accounts));
        }

        if (LimitsView.CanAddAccount(d) && installed)
        {
            actions.Children.Add(Btn("Add account", () => LimitsView.AddAccount(x, d), false, "add"));
        }

        if ((accounts.Find(a => a.Id == _account)?.AccountFolder ?? info?.Folder) is { } folder)
        {
            actions.Children.Add(Btn("Open config folder", () => PathUtil.OpenFolder(folder), false, "folder_open"));
        }

        if (d.Logs.Count > 0)
        {
            actions.Children.Add(Btn("View logs", () => x.Go("Logs:" + (_account ?? d.Id)), false, "document_text"));
        }

        actions.Children.Add(Btn("Hide", () => AppActions.Hide(x, d), false, "eye_off").With(b => ToolTip.SetTip(b, "Hide this app everywhere. Undo in Settings.")));
        if (d.Origin == AppOrigin.Custom)
        {
            actions.Children.Add(DangerBtn("Remove app", () => AppActions.RemoveApp(x, d), "delete"));
        }

        var head = new DockPanel();
        DockPanel.SetDock(actions, Dock.Right);
        head.Children.Add(actions);
        head.Children.Add(Row(AppLogo(d.Logo, d.Category, Sizes.LogoXL), title));

        var sp = new StackPanel
        {
            Spacing = Space.XL,
            Children = { head }
        };
        if (info?.Folder is { } f)
        {
            sp.Children.Add(Row(Txt("Config folder", TextSize.Description, false, Muted), Mono(f)));
        }

        if (d.Notes != null)
        {
            sp.Children.Add(Beside(Icon("info", IconSize.S).Themed(TextElement.ForegroundProperty, Muted),
                Txt(d.Notes, TextSize.Description, false, Muted).With(t => t.TextWrapping = Avalonia.Media.TextWrapping.Wrap)));
        }

        return sp;
    }

    private Control Plugins(AppDefinition d, List<Item> items)
    {
        var plugins = items.Where(i => i.Kind == "Plugin").OrderBy(i => i.Name, StringComparer.OrdinalIgnoreCase).ThenBy(i => Levels.Rank(i.Level)).ToList();
        if (d.PluginManifest == null && d.Plugins.Count == 0 && plugins.Count == 0)
        {
            return new Panel();
        }

        var manage = d.PluginCommands != null;
        var rows = plugins.Select(p => new TableRow(
        [
            Table.NameDesc(p.Name, p.Description == "" ? p.Path : p.Description, true), LevelCell(p), p.Version is { Length: > 0 } v ? Txt(v, TextSize.TableCell) : Txt("–", TextSize.TableCell, false, Muted),
            Txt(items.Count(i => i.Plugin == p.Name && i.Kind == "Skill").ToString()),
            Row(IconBtn("copy", "Copy path", () => Toast.Copy(x.Owner, p.Path)), manage && p.Account == null ? IconBtn("delete", "Remove plugin", () => AppActions.RemovePlugin(x, d, p)) : new Panel())
        ], () => x.Open(p)));
        var cols = new[] { Cols.Name("Plugin", "3*"), Cols.Level(), Cols.Version(), Cols.Count("Skills"), Cols.Actions() };
        return Section("puzzle_piece", $"Plugins · {plugins.Count}", Table.Build(cols, rows, "No plugins installed."),
            manage ? [Btn("Add plugin", () => AppActions.AddPlugin(x, d), true, "add")] : []);
    }

    /// <summary>The page was left: see <see cref="ItemBrowser.Leave"/>.</summary>
    public void Leave()
    {
        _skillFilter?.Leave();
        _skillFill = () => { };
        _skillSearch = null;
        _configBar?.Leave();
        _configFill = () => { };
    }

    private Border Skills(AppDefinition d, List<Item> items)
    {
        var filter = _skillFilter ??= new SkillFilter("Skill", null, () => _skillQuery, () => _skillFill(), () =>
        {
            _skillQuery = "";
            _skillSearch?.Text = "";
        });
        if (_skillsApp != d.Id)
        {
            _skillsApp = d.Id;
            filter.Reset();
            _skillQuery = "";
        }
        var skills = items.Where(i => i.Kind == "Skill").OrderBy(i => i.Name, StringComparer.OrdinalIgnoreCase).ThenBy(i => Levels.Rank(i.Level)).ToList();
        var index = new ItemSearch(skills, ItemAuthor.For(x.S.Items));
        var query = SearchQuery.Empty;
        TableRow Row(Item s) => new(
        [
            Table.NameDesc(s.Name, s.Description, marks: query), LevelCell(s), InvokeCell(s), Txt(From(s), TextSize.Description, false, Muted),
            W.Row(IconBtn("folder_open", "Open folder", () => PathUtil.OpenFolder(s.Path)), IconBtn("copy", "Copy path", () => Toast.Copy(x.Owner, s.Path)),
                SkillManager.CannotRemove(s) == null ? IconBtn("delete", "Remove skill", () => AppActions.RemoveSkill(x, s)) : new Panel())
        ], () => x.Open(s));
        var cols = new[] { Cols.Name("Skill", "2.6*"), Cols.Level(), Cols.Type("Invoked by", HeaderHelp.InvokedBy), new Col("From", ".9*"), Cols.Actions() };
        var body = new ContentControl();
        void Fill()   // re-renders only the table, so the tool bar keeps its focus and open menu
        {
            if (skills.Count == 0)
            {
                body.Content = Table.Build(cols, [], "No skills found.");
                return;
            }

            query = SearchQuery.Parse(_skillQuery);
            body.Content = Table.Virtual(cols, filter.RowMakers(filter.Apply([.. index.Find(query)], skills), Row, cols.Length, Fill), "No skills match the search or these filters.");
        }
        _skillFill = Fill;
        var search = _skillSearch = SearchBox("Search skills by name, description or author").With(b => b.Text = _skillQuery)
            .OnPause(q =>
            {
                _skillQuery = q;
                Fill();
            });
        var bar = filter.Bar.Build(search, SearchHelp.Button()).With(b => b.IsVisible = skills.Count > 0);
        Fill();
        var add = AppActions.CanAddSkill(x, d) ? [Btn("Add skill", () => AppActions.AddSkill(x, d), true, "add")] : Array.Empty<Control>();
        return Section("sparkle", $"Skills · {skills.Count}", new StackPanel
        {
            Spacing = Space.XL,
            Children = { bar, body }
        }, add);
    }
}
