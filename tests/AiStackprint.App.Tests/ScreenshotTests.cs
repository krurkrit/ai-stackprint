// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Text.Json.Nodes;

using AiStackprint.Models;
using AiStackprint.Services;
using AiStackprint.Ui;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;

using Xunit;

namespace AiStackprint.App.Tests;

/// <summary>
/// Screenshots of the app: every page and the main features, light and dark, drawn by the real theme on the headless Skia platform.
/// They are written only when the environment variable <c>STACKPRINT_SHOTS</c> names a folder (build/test-and-capture.ps1 sets it); otherwise these tests do nothing.
/// Each shot also checks that the page finished loading, so a page stuck on its loading icon fails here.
/// </summary>
public sealed partial class ScreenshotTests : IDisposable
{
    private static readonly string? _out = Environment.GetEnvironmentVariable("STACKPRINT_SHOTS");
    private static readonly string[] _themes = ["Light", "Dark"];
    private static readonly string? _language = Environment.GetEnvironmentVariable("STACKPRINT_SHOTS_LANGUAGE");   // a language file to show the pages in
    private readonly string _tmp = Directory.CreateTempSubdirectory("aishots-").FullName;

    public ScreenshotTests()
    {
        if (_language != null)
        {
            T.Use(LanguageFile.Read(File.ReadAllText(_language)).File);
        }
    }

    public void Dispose()
    {
        T.Use(null);
        Theme.Appearance(Application.Current!, SettingsStore.Defaults());
        Directory.Delete(_tmp, true);
    }

    private static void Style(string theme, Action<Settings>? change = null)
    {
        var s = SettingsStore.Defaults();
        s.Theme = theme;
        change?.Invoke(s);
        Theme.Appearance(Application.Current!, s);
    }

    private static void Settle() => Dispatcher.UIThread.RunJobs();

    private static bool Loading(Window w) => w.GetVisualDescendants().Any(v => v.Classes.Contains(Busy.Class) && v.IsEffectivelyVisible);

    /// <summary>Runs the UI until no loading icon has shown for 300 ms (a delayed one appears only after a moment).</summary>
    private static void WaitLoaded(Window w)
    {
        Settle();
        var idle = DateTime.MaxValue;
        Ui.WaitUntil(() =>
        {
            if (Loading(w)) { idle = DateTime.MaxValue; }
            else if (idle == DateTime.MaxValue) { idle = DateTime.UtcNow; }
            return DateTime.UtcNow - idle > TimeSpan.FromMilliseconds(300);
        }, 15000);
    }

    private static void Shot(Window w, string name)
    {
        WaitLoaded(w);
        using var frame = w.CaptureRenderedFrame();
        Assert.NotNull(frame);
        Directory.CreateDirectory(_out!);
#pragma warning disable CS0618 // the options overload has no public encoder class in this Avalonia version; Save(path) writes a PNG
        frame.Save(Path.Combine(_out!, name + ".png"));
#pragma warning restore CS0618
    }

    /// <summary>A window on the theme's main background, so a page looks as it does next to the side menu.</summary>
    private static Window Open(Control content, double width = 1280, double height = 900)
    {
        var w = new Window
        {
            Width = width,
            Height = height,
            Content = new Border { Child = content }.Themed(Border.BackgroundProperty, W.MainKey)
        };
        w.Show();
        Settle();
        return w;
    }

    private AppState State()
    {
        var project = Directory.CreateDirectory(Path.Combine(_tmp, "demo-project")).FullName;
        File.WriteAllText(Path.Combine(project, "AGENTS.md"), "# Rules\nUse tabs.\n");
        File.WriteAllText(Path.Combine(project, "CLAUDE.md"), "# Claude\nSee @AGENTS.md\n");
        var s = new AppState
        {
            Defs =
            [
                new AppDefinition
                {
                    Id = "claude-code",
                    Name = "Claude Code",
                    Category = "agent",
                    Context = "claude"   // reads CLAUDE.md, as the real definition does
                },
                new AppDefinition
                {
                    Id = "gemini-cli",
                    Name = "Gemini CLI",
                    Category = "cli"
                },
                new AppDefinition
                {
                    Id = "cursor",
                    Name = "Cursor",
                    Category = "ide"
                },
            ],
            Apps =
            [
                new AppInfo("claude-code", "Claude Code", "agent", null, true, null),
                new AppInfo("gemini-cli", "Gemini CLI", "cli", null, true, null),
                new AppInfo("cursor", "Cursor", "ide", null, false, null),
            ],
            Items =
            [
                Skill("pdf-tools", "User", ["Agent", "User"]),
                Skill("review", "User", ["Agent"]),
                Skill("deploy", "Project", ["User"]),
                new Item("Plugin", "git-helper", "Git tools", "Claude Code", "User", Path.Combine(_tmp, "plugin")) { App = "claude-code" },
                new Item("Command", "ship", "Ship it", "Claude Code · git-helper", "User", Path.Combine(_tmp, "plugin", "commands", "ship.md"))
                {
                    App = "claude-code",
                    Plugin = "git-helper"
                },
                new Item("Config", "settings.json", "settings", "Claude Code", "User", "/u/.claude/settings.json") { App = "claude-code" },   // the file the hooks and permissions come from
            ],
            Mcp = [new McpServer("fs-server", "npx -y fs@1.0.0", "/u/.claude.json", null, false)
            {
                Apps = ["claude-code"],
                Level = "User"
            }],
            Hooks = [new Hook("Stop", null, "echo done", "command", "/u/.claude/settings.json") { Apps = ["claude-code"] }],
            Permissions = [new Permission("Allow", "Bash(*)", "/u/.claude/settings.json") { Apps = ["claude-code"], Note = Phrase.Raw("Any shell command runs without asking."), Risk = Permissions.Warning }, new Permission("Deny", "Read(~/.ssh/**)", "/u/.claude/settings.json") { Apps = ["claude-code"] }],
        };
        s.Health = [new HealthIssue("Skills", "review", "claude-code", new Finding(Phrase.Raw("No description: the agent cannot tell when to use it."), true), s.Items[1]),
            new HealthIssue("Config files", "settings.json", "claude-code", new Finding(Phrase.Raw("Claude Code deletes its session files after 30 days (cleanupPeriodDays is not set), so Usage keeps only the counts of older days."), false)) { Fix = CleanupPeriod.Fix }];
        s.ProjectHealth = [];
        s.Projects.Add(project);
        s.ContextProjects.UnionWith(s.Projects);
        return s;
    }

    private Item Skill(string name, string level, IReadOnlyList<string> invokers) =>
        new("Skill", name, name + " skill", "Claude Code", level, Path.Combine(_tmp, name, "SKILL.md"))
        {
            App = "claude-code",
            Invokers = invokers
        };

    private static Ctx Context(AppState s, Window? owner = null) => new(s, owner ?? new Window(), _ => { }, () => { }) { Limits = new LimitsService(() => s.Settings) };

    /// <summary>Files for the items whose pages are pictured: a page reads its item's folder.</summary>
    private void ItemFiles()
    {
        foreach (var (file, text) in new[]
        {
            (Path.Combine("pdf-tools", "SKILL.md"), "---\nname: pdf-tools\ndescription: pdf-tools skill\nallowed-tools: Read, Bash\n---\n\n# PDF tools\n\nRead and fill PDF forms.\n\n- Extract text and tables\n- Fill fields\n"),
            (Path.Combine("plugin", "README.md"), "# git-helper\n\n<img src=\"logo.png\" alt=\"Logo\" width=\"96\">\n\nGit commands for everyday work: see **[ship](commands/ship.md)**,\nhttps://git-scm.com and ~~the old way~~.\n\n![Build](build.svg) [Contents](#use)\n\n---\n\n## Use\n\n1. Commit\n2. Run `ship`\n\n- [x] Tag\n- [ ] Push\n\n> **Note**\n> - quoted list\n\n| Command | Does |\n|---|---|\n| [ship](commands/ship.md) | releases |\n\n```sh\ngit push --tags\n```\n"),
            (Path.Combine("plugin", "commands", "ship.md"), "---\ndescription: Ship it\nargument-hint: [version]\n---\n\nTag the release and push it.\n")
        })
        {
            var path = Path.Combine(_tmp, file);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, text);
        }

        File.WriteAllText(Path.Combine(_tmp, "plugin", "build.svg"), "<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"90\" height=\"20\"><rect width=\"37\" height=\"20\" fill=\"#555\"/><rect x=\"37\" width=\"53\" height=\"20\" fill=\"#4c1\"/><g fill=\"#fff\" font-family=\"Verdana,sans-serif\" font-size=\"11\"><text x=\"6\" y=\"14\">build</text><text x=\"43\" y=\"14\">passing</text></g></svg>");
        File.WriteAllBytes(Path.Combine(_tmp, "plugin", "logo.png"), Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAMAAAABgCAIAAADEouq+AAAAw0lEQVR42u3SMQ0AAAgEsVeHMDQhEA8sLE2q4HKpHjiLBBgIA2EgDAQGwkAYCAOBgTAQBsJAYCAMhIEwEBgIA2EgDISBwEAYCANhIDAQBsJAGAgMhIEwEAYCA2EgDISBMBAYCANhIAwEBsJAGAgDgYEwEAbCQGAgDISBMBAYCANhIAyEgcBAGAgDYSAwEAbCQBgIDISBMBAGAgNhIAyEgTAQGAgDYSAMBAbCQBgIA4GBMBAGwkBgIAyEgTAQBgID8TPQAoxf5jfzcRdzAAAAAElFTkSuQmCC"));
    }

    private static Control ContentTab(Control page)
    {
        Avalonia.LogicalTree.LogicalExtensions.GetLogicalDescendants(page).OfType<TabControl>().First().SelectedIndex = 1;
        return page;
    }

    /// <summary>The page of the first item of a kind.</summary>
    private static Control ItemPage(Ctx x, string kind)
    {
        x.Item = ItemBrowser.Key(x.S.Items.First(i => i.Kind == kind));
        var page = new LibraryView(x, kind).Build();
        x.Item = null;
        return page;
    }

    [AvaloniaFact]
    public void Every_page_in_light_and_dark()
    {
        Assert.SkipUnless(_out != null, "Set STACKPRINT_SHOTS to a folder to write screenshots.");
        using var home = new FakeHome();   // the project page reads instruction files from the home folder too
        var s = State();
        ItemFiles();
        var x = Context(s);
        var pages = new (string Name, Func<Control> Build, double Height)[]
        {
            ("dashboard", () => DashboardView.Build(x), 1100),
            ("apps", () => new AppsView(x).Build(), 900),
            ("app-claude-code", () => new AppDetailView(x).Build("claude-code"), 1000),
            ("plugins", () => new LibraryView(x, "Plugin").Build(), 900),
            ("skills", () => new LibraryView(x, "Skill").Build(), 900),
            ("commands", () => new LibraryView(x, "Command").Build(), 900),
            ("agents", () => new LibraryView(x, "Agent").Build(), 900),
            ("skill-detail", () => ItemPage(x, "Skill"), 900),
            ("plugin-detail", () => ItemPage(x, "Plugin"), 900),
            ("command-detail", () => ItemPage(x, "Command"), 900),
            ("plugin-content", () => ContentTab(ItemPage(x, "Plugin")), 1200),
            ("servers", () => new McpView(x).Build(), 900),
            ("hooks", () => new HooksView(x).Build(), 900),
            ("permissions", () => new PermissionsView(x).Build(), 900),
            ("usage", () => new UsageView(x).Build(), 1000),
            ("models", () => new ModelsView(x).Build(), 1000),
            ("logs", () => new LogsView(x).Build(null), 900),
            ("health", () => new HealthView(x).Build(), 900),
            ("project", () => new ProjectView(x, _ => { }, _ => { }).Build(s.Projects[0]), 900),
            ("project-skills", () =>
            {
                s.State.ProjectTab = "Skills";
                var page = new ProjectView(x, _ => { }, _ => { }).Build(s.Projects[0]);
                s.State.ProjectTab = "Overview";
                return page;
            }, 900),
            ("project-instructions", () =>
            {
                s.State.ProjectTab = "Instructions";
                var page = new ProjectView(x, _ => { }, _ => { }).Build(s.Projects[0]);
                s.State.ProjectTab = "Overview";
                return page;
            }, 900),
            ("settings", () => new SettingsView(x).Build(), 2600),
        };
        foreach (var theme in _themes)
        {
            Style(theme);
            foreach (var (name, build, height) in pages)
            {
                var w = Open(build(), 1280, height);
                Shot(w, $"page-{name}-{theme.ToLowerInvariant()}");
                w.Close();
            }

            var apps = Dialogs.ProjectAppsChoice(s.Projects[0], true, ProjectApps.Offered(s.Apps, s.Settings.ProjectApps.ToHashSet()), s.Settings.ProjectApps.ToHashSet(), _ => { });
            apps.Show();   // as the dialog opens, at its own size
            Settle();
            Shot(apps, $"page-project-apps-{theme.ToLowerInvariant()}");
            apps.Close();
        }
    }

    [AvaloniaFact]
    public void Font_settings_in_their_states()
    {
        Assert.SkipUnless(_out != null, "Set STACKPRINT_SHOTS to a folder to write screenshots.");
        foreach (var theme in _themes)
        {
            Style(theme);
            var set = new FontRuleSet(SettingsStore.Defaults().Fonts);
            var rows = new StackPanel
            {
                Spacing = Space.L,
                Margin = new Thickness(Space.XXL),
                Width = 760
            };
            var controls = new List<FontSetting>();
            foreach (var role in FontRoles.All)
            {
                var c = new FontSetting(set, role.Key, ["Inter", "Roboto", "Noto Sans", "JetBrains Mono", "Fira Code"], edited => controls.Where(o => o != edited).ToList().ForEach(o => o.Refresh()));
                controls.Add(c);
                rows.Children.Add(W.Row(W.Txt(role.Label.English, TextSize.Body, false, W.Muted).With(t => t.Width = Widths.Label), c.View));
            }

            var w = Open(rows, 900, 420);
            Shot(w, $"fonts-default-{theme.ToLowerInvariant()}");

            set.SetMode(FontRoles.Name, FontProp.Weight, FontMode.Set);      // own weight
            set.SetMode(FontRoles.MenuItem, FontProp.Size, FontMode.Adjust);         // adjusted size (the offset)
            set.SetNumber(FontRoles.MenuItem, FontProp.Size, 2);
            set.SetParent(FontRoles.CardTitle, "");                                 // no parent: every field its own value
            controls.ForEach(c => c.Refresh());
            Shot(w, $"fonts-edited-{theme.ToLowerInvariant()}");
            w.Close();
        }
    }

    [AvaloniaFact]
    public void Colors_in_each_themes_own_column()
    {
        Assert.SkipUnless(_out != null, "Set STACKPRINT_SHOTS to a folder to write screenshots.");
        foreach (var theme in _themes)
        {
            Settings? s = null;
            Style(theme, st =>
            {
                st.Light.Card = "#FFF8EC";
                st.Dark.Text = "#E8E2D0";
                s = st;
            });
            var w = Open(new Border { Padding = new Thickness(Space.XXL), Child = new StackPanel { Spacing = Space.XL, Children = { ColorSettings.Build(s!, change => change()), ChartPaletteSettings.Build(s!, change => change()) } } }, 1100, 1500);
            Shot(w, $"colors-{theme.ToLowerInvariant()}");
            w.Close();
        }
    }

    [AvaloniaFact]
    public void Chart_colors_with_a_generator_mode()
    {
        Assert.SkipUnless(_out != null, "Set STACKPRINT_SHOTS to a folder to write screenshots.");
        foreach (var theme in _themes)
        {
            foreach (var mode in new[] { ChartColors.PhaseLoop, ChartColors.Ramp })
            {
                Settings? s = null;
                Style(theme, st =>
                {
                    st.ChartColors.Mode = mode;
                    s = st;
                });
                var w = Open(new Border { Padding = new Thickness(Space.XXL), Child = ChartPaletteSettings.Build(s!, change => change()) }, 1100, 900);
                Shot(w, $"chart-colors-{mode}-{theme.ToLowerInvariant()}");
                var generated = w.GetVisualDescendants().OfType<Button>().First(b => ToolTip.GetTip(b) is string t && t.StartsWith("Slot 9 ", StringComparison.Ordinal));
                var content = (Control)((Flyout)generated.Flyout!).Content!;
                w.Close();
                var swatch = w.GetVisualDescendants().OfType<Button>().First(b => ToolTip.GetTip(b) is string t && t.StartsWith("Slot 1 ", StringComparison.Ordinal));
                var picker = (Control)((Flyout)swatch.Flyout!).Content!;
                var pop = Open(new Border { Padding = new Thickness(Space.XL), Child = content, HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Left, VerticalAlignment = Avalonia.Layout.VerticalAlignment.Top }.Themed(Border.BackgroundProperty, W.Surface), 360, 200);   // as wide as a pop-up: its content
                Shot(pop, $"chart-colors-{mode}-slot-{theme.ToLowerInvariant()}");   // a generated color's pop-up
                pop.Close();
                pop = Open(new Border { Child = picker, HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Left, VerticalAlignment = Avalonia.Layout.VerticalAlignment.Top }, 760, 660);   // the pop-up's own dialog card, with its shadow
                Shot(pop, $"chart-colors-{mode}-picker-{theme.ToLowerInvariant()}");   // a palette color's picker, its code box on top, the preview beside it
                var tabs = picker.GetVisualDescendants().OfType<TabControl>().First();
                tabs.SelectedIndex = tabs.ItemCount - 1;
                Avalonia.Threading.Dispatcher.UIThread.RunJobs();
                Shot(pop, $"chart-colors-{mode}-oklch-{theme.ToLowerInvariant()}");   // its OKLCH tab
                pop.Close();
            }
        }
    }
}
