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
            return Page(Txt(T.Get("app.gone"), TextSize.Body, false, Muted));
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

    public static string LevelLabel(Item i) => Levels.Name(i.Level) + (LevelOf(i) is { } of ? " · " + of : "");

    /// <summary>The project or the account a level belongs to, or null.</summary>
    private static string? LevelOf(Item i) => i.Level is "Project" or "Local" && i.Project != null ? Ctx.ProjectName(i.Project) : i.Account;

    /// <summary>The level, and under it the project or the account it belongs to (a narrow column would cut "Project · name" to "Project · …").</summary>
    public static Control LevelCell(Item i)
    {
        var level = Level(i.Level, appWord: i.LevelLabel);
        if (LevelOf(i) is not { } of)
        {
            return level;
        }

        var project = Txt(of, TextSize.Description, false, Muted).With(t =>
        {
            t.TextWrapping = Avalonia.Media.TextWrapping.NoWrap;
            t.TextTrimming = Avalonia.Media.TextTrimming.CharacterEllipsis;
            ToolTip.SetTip(t, LevelLabel(i));
        });
        return new StackPanel { VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center, Children = { level, project } };
    }

    /// <summary>Where a skill came from: its plugin, the app itself (bundled) or a skills folder.</summary>
    public static string From(Item i) => ItemNames.From(SkillMatch.From(i));

    /// <summary>Who can start a skill, from its SKILL.md front matter.</summary>
    public static Control InvokeCell(Item i)
    {
        var label = SkillMatch.Label(i);
        var tip = label switch
        {
            "User only" => T.Get("library.invoked.user.tip"),
            "Agent only" => T.Get("library.invoked.agent.tip"),
            _ => T.Get("library.invoked.both.tip")
        };
        return Txt(ItemNames.Invoked(label), TextSize.Description).With(t => ToolTip.SetTip(t, tip));
    }

    private StackPanel Header(AppDefinition d, AppInfo? info, string parent, List<AppDefinition> accounts)
    {
        var installed = info?.Installed == true;
        var chips = (StackPanel)Row(Chip(AppCategories.One(d.Category)),
            installed ? Status(T.Get("status.installed")) : Chip(T.Get("status.notFound"), BorderKey));
        if (d.Origin == AppOrigin.Custom)
        {
            chips.Children.Add(Chip(T.Get("app.custom")));
        }

        var title = new StackPanel
        {
            Spacing = Space.M,
            VerticalAlignment = VerticalAlignment.Center,
            Children = { H1(T.Get("apps.title"), parent, d.Name), chips }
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
            actions.Children.Add(Btn(T.Get("accounts.add"), () => LimitsView.AddAccount(x, d), false, "add"));
        }

        if ((accounts.Find(a => a.Id == _account)?.AccountFolder ?? info?.Folder) is { } folder)
        {
            actions.Children.Add(Btn(T.Get("app.openConfigFolder"), () => PathUtil.OpenFolder(folder), false, "folder_open"));
        }

        if (d.Logs.Count > 0)
        {
            actions.Children.Add(Btn(T.Get("app.viewLogs"), () => x.Go("Logs:" + (_account ?? d.Id)), false, "document_text"));
        }

        actions.Children.Add(Btn(T.Get("app.hide"), () => AppActions.Hide(x, d), false, "eye_off").With(b => ToolTip.SetTip(b, T.Get("app.hide.tip"))));
        if (d.Origin == AppOrigin.Custom)
        {
            actions.Children.Add(DangerBtn(T.Get("actions.removeApp"), () => AppActions.RemoveApp(x, d), "delete"));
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
            sp.Children.Add(Row(Txt(T.Get("addApp.folder"), TextSize.Description, false, Muted), Mono(f)));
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
            Row(IconBtn("copy", T.Get("library.copyPath"), () => Toast.Copy(x.Owner, p.Path)), manage && p.Account == null ? IconBtn("delete", T.Get("library.removePlugin"), () => AppActions.RemovePlugin(x, d, p)) : new Panel())
        ], () => x.Open(p)));
        var cols = new[] { Cols.Name(T.Get("library.column.plugin"), "3*"), Cols.Level(), Cols.Version(), Cols.Count(T.Get("apps.column.skills")), Cols.Actions() };
        return Section("puzzle_piece", T.Get("app.plugins", ("count", plugins.Count)), Table.Build(cols, rows, T.Get("app.plugins.none")),
            manage ? [Btn(T.Get("library.addPlugin"), () => AppActions.AddPlugin(x, d), true, "add")] : []);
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
            W.Row(IconBtn("folder_open", T.Get("common.openFolder"), () => PathUtil.OpenFolder(s.Path)), IconBtn("copy", T.Get("library.copyPath"), () => Toast.Copy(x.Owner, s.Path)),
                SkillManager.CannotRemove(s) == null ? IconBtn("delete", T.Get("library.removeSkill"), () => AppActions.RemoveSkill(x, s)) : new Panel())
        ], () => x.Open(s));
        var cols = new[] { Cols.Name(T.Get("library.column.skill"), "2.6*"), Cols.Level(), Cols.Type(T.Get("filter.invokedBy"), HeaderHelp.InvokedBy), new Col(T.Get("filter.from"), ".9*"), Cols.Actions() };
        var body = new ContentControl();
        void Fill()   // re-renders only the table, so the tool bar keeps its focus and open menu
        {
            if (skills.Count == 0)
            {
                body.Content = Table.Build(cols, [], T.Get("library.skills.none"));
                return;
            }

            query = SearchQuery.Parse(_skillQuery);
            body.Content = Table.Virtual(cols, filter.RowMakers(filter.Apply([.. index.Find(query)], skills), Row, cols.Length, Fill), T.Get("app.skills.noMatch"));
        }
        _skillFill = Fill;
        var search = _skillSearch = SearchBox(T.Get("app.skills.search")).With(b => b.Text = _skillQuery)
            .OnPause(q =>
            {
                _skillQuery = q;
                Fill();
            });
        var bar = filter.Bar.Build(search, SearchHelp.Button()).With(b => b.IsVisible = skills.Count > 0);
        Fill();
        var add = AppActions.CanAddSkill(x, d) ? [Btn(T.Get("library.addSkill"), () => AppActions.AddSkill(x, d), true, "add")] : Array.Empty<Control>();
        return Section("sparkle", T.Get("app.skills", ("count", skills.Count)), new StackPanel
        {
            Spacing = Space.XL,
            Children = { bar, body }
        }, add);
    }
}
