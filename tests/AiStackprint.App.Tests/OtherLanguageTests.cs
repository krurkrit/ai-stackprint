// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using AiStackprint.Services;
using AiStackprint.Ui;

using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;

using Xunit;

namespace AiStackprint.App.Tests;

/// <summary>
/// The shared controls in a made-up language, every text in ⟦ ⟧: a text without them was read too early or is still in the code. Filters keep working, because
/// a field and a level are told apart by id and value, never by what is on screen.
/// </summary>
public sealed class OtherLanguageTests : IDisposable
{
    public void Dispose() => T.Use(null);

    internal static string Marked(string s) => $"⟦{s}⟧";

    internal static LanguageFile Language()
    {
        var strings = EnglishTexts.All.Where(t => !t.Key.StartsWith("date.", StringComparison.Ordinal))
            .ToDictionary(t => t.Key, t => new LanguageText(t.Value.Text.Forms.ToDictionary(f => f.Key, f => Marked(f.Value))));
        strings["date.months.short"] = new(string.Join(",", Enumerable.Range(1, 12).Select(m => "m" + m)));
        strings["date.days"] = new("too, few");
        return new("de", "Test", "Test", [], strings);
    }

    [AvaloniaFact]
    public void The_Apps_chart_makes_room_for_a_level_name_that_is_longer_than_the_English_one()
    {
        T.Use(Language() with { Strings = new Dictionary<string, LanguageText> { ["level.user"] = new("Benutzerverzeichnis") } });
        var flow = AppToolkit.From([new Item("Skill", "a", "", "", "User", "/p/a") { App = "claude-code" }], [], [new("claude-code", "Claude Code", "agent", null, true, null)]);
        var chart = new FlowChart(flow, _ => { });
        var w = new Window { Width = 900, Height = 600, Content = chart };
        w.Show();
        Dispatcher.UIThread.RunJobs();

        Assert.True(chart.LabelsEnd <= chart.Bounds.Width, $"{chart.LabelsEnd} of {chart.Bounds.Width}");
    }

    [AvaloniaFact]
    public void Filters_levels_and_columns_follow_the_language_and_keep_their_choice()
    {
        var s = new AppState
        {
            Mcp =
            [
                new McpServer("mine", "npx a", "/u/.claude.json", Phrase.Dots(Phrase.Of("servers.note.notPinned", ("package", "a")), Phrase.Of("note.disabled")), true) { Apps = ["claude-code"], Level = "User" },
                new McpServer("shared", "npx b", "/r/.mcp.json", null, false) { Apps = ["claude-code"], Level = "Project", Project = "/r" }
            ]
        };
        var w = new Window { Width = 1200, Height = 800 };
        McpView? view = null;
        view = new McpView(new Ctx(s, w, _ => { }, () => { }) { Refresh = () => w.Content = view!.Build() });
        w.Content = view.Build();
        w.Show();
        Dispatcher.UIThread.RunJobs();
        Ui.FilterOnly(w, "Level", "User");
        Assert.DoesNotContain("shared", Ui.Texts(w));

        T.Use(Language());   // the page and its filters were made in English
        w.Content = view.Build();
        Dispatcher.UIThread.RunJobs();
        var texts = Ui.Texts(w);
        Assert.Contains("mine", texts);
        Assert.DoesNotContain("shared", texts);
        Assert.Contains(Marked("User"), texts);
        Assert.Contains(Marked("Name"), texts);
        Assert.Contains(Marked("Servers"), texts);
        Assert.Contains($"{Marked("Not pinned: a")} · {Marked("disabled")}", texts);   // a note made in Core
        Assert.DoesNotContain(texts, t => t is "Servers" or "Runs" or "Source" or "Level" or "App");
        Assert.Contains(texts, t => t.Contains($"{Marked("Level")}: {Marked("User")}", StringComparison.Ordinal) && t.Contains(Marked("1 of 2"), StringComparison.Ordinal));
        Ui.FilterOnly(w, Marked("Level"), Marked("Project"));
        Assert.Contains("shared", Ui.Texts(w));
        w.Close();
    }

    [AvaloniaFact]
    public void Health_names_its_areas_and_severities_in_the_language_and_keeps_the_filters()
    {
        var s = new AppState
        {
            Health =
            [
                new HealthIssue("Skills", "review", "claude-code", new Finding(Phrase.Of("finding.skill.noDescription"), true)),
                new HealthIssue("Config files", "settings.json", "claude-code", new Finding(Phrase.Of("finding.cleanup.counts"), false))
            ],
            ProjectHealth = []
        };
        var w = new Window { Width = 1200, Height = 800 };
        var view = new HealthView(new Ctx(s, w, _ => { }, () => { }));
        w.Content = view.Build();
        w.Show();
        Dispatcher.UIThread.RunJobs();
        Ui.FilterOnly(w, "Severity", "Warning");

        T.Use(Language());
        w.Content = view.Build();
        Dispatcher.UIThread.RunJobs();
        var texts = Ui.Texts(w);
        Assert.Contains(Marked("Health"), texts);
        Assert.Contains(Marked("Skills") + " · 1", texts);
        Assert.Contains(Marked("No description: the agent cannot tell when to use it."), texts);
        Assert.DoesNotContain(Marked("Usage keeps only the counts of older days."), texts);
        Assert.Contains($"{Marked("Severity")}: {Marked("Warning")}", Ui.Texts(w).First(t => t.Contains(Marked("1 of 2"), StringComparison.Ordinal)), StringComparison.Ordinal);
        Ui.FilterOnly(w, Marked("Severity"), Marked("Guideline"));
        Assert.Contains(Marked("Config files") + " · 1", Ui.Texts(w));
        w.Close();
    }

    [AvaloniaFact]
    public void Skills_and_a_skills_page_are_in_the_language_and_keep_filters_and_grouping()
    {
        using var home = new FakeHome();
        Item Skill(string name, params string[] by) => new("Skill", name, "Does it", "Claude Code", "User", Path.Combine(home.Root, ".claude", "skills", name, "SKILL.md")) { App = "claude-code", Invokers = by };
        var s = new AppState { Items = [Skill("review", "Agent", "User"), Skill("pdf-tools", "User")] };
        var w = new Window { Width = 1200, Height = 800 };
        var x = new Ctx(s, w, _ => { }, () => { });
        var view = new LibraryView(x, "Skill");
        w.Content = view.Build();
        w.Show();
        Dispatcher.UIThread.RunJobs();
        Ui.FilterOnly(w, "Invoked by", "User only");
        Assert.DoesNotContain("review", Ui.Texts(w));

        T.Use(Language());
        w.Content = view.Build();
        Dispatcher.UIThread.RunJobs();
        var texts = Ui.Texts(w);
        Assert.Contains(Marked("Skills"), texts);
        Assert.Contains(Marked("Skill"), texts);
        Assert.Contains(Marked("User only"), texts);
        Assert.Contains("pdf-tools", texts);
        Assert.DoesNotContain("review", texts);
        Assert.DoesNotContain(texts, t => t is "User only" or "Skills" or "none recorded" or "Invoked by");
        Ui.FilterOnly(w, Marked("From"), Marked("Folder"));
        Assert.Contains("pdf-tools", Ui.Texts(w));

        x.Item = ItemBrowser.Key(s.Items[0]);
        w.Content = view.Build();
        Dispatcher.UIThread.RunJobs();
        texts = Ui.Texts(w);
        Assert.Contains(Marked("Description"), texts);
        Assert.Contains(Marked("Agent and User"), texts);
        Assert.Contains(Marked("In context"), texts);
        Assert.Contains(Marked("Details"), texts);
        Assert.DoesNotContain(texts, t => t is "Description" or "Path" or "Size" or "Tags" or "Details" or "Content" or "From" or "Folder" or "User");
        w.Close();
    }

    [AvaloniaFact]
    public void The_dashboard_and_the_hook_diagrams_are_in_the_language()
    {
        var s = new AppState
        {
            Apps = [new AppInfo("claude-code", "Claude Code", "cli", null, true, null)],
            Items = [new Item("Skill", "review", "Does it", "Claude Code", "User", "/u/.claude/skills/review/SKILL.md") { App = "claude-code" }]
        };
        T.Use(Language());
        var w = new Window { Width = 1400, Height = 1000 };
        w.Content = DashboardView.AppToolkits(new Ctx(s, w, _ => { }, () => { }));
        w.Show();
        Dispatcher.UIThread.RunJobs();
        Assert.Contains(Marked("Apps"), Ui.Texts(w));
        w.Close();

        var flow = Ui.Show(new HookFlow([new Hook("Stop", null, "echo a", "command", "/u/.claude/settings.json") { Apps = ["claude-code"] }]));   // opens on the app that has hooks
        Assert.Contains(Marked("Each turn"), Ui.Texts(flow));
        Assert.Contains(Marked("The tool runs"), Ui.Texts(flow));
        Assert.DoesNotContain(Ui.Texts(flow), t => t.Contains("hookFlow.", StringComparison.Ordinal));   // the ids are read, not shown
        flow.Close();
    }

    [AvaloniaFact]
    public void Help_is_in_the_language()
    {
        T.Use(Language());
        foreach (var help in new[] { Levels.Help(), HeaderHelp.Servers(), HeaderHelp.Categories(), HeaderHelp.InvokedBy() })
        {
            var w = Ui.Show(help);
            Assert.All(Ui.Texts(w), t => Assert.True(t.StartsWith('⟦') || t is "MCP" or "LSP", t));
            w.Close();
        }
    }

    [Fact]
    public void An_alert_rule_reads_in_the_language()
    {
        T.Use(Language());
        var rule = new AlertRule { Event = AlertRuleCheck.SignInEvent, App = "claude-code" };
        Assert.Equal(Marked("When it needs sign-in again"), T.Get(AlertRuleText.Sentence(rule)));
        var alert = SignInAlerts.Make(rule, "claude-code", "Claude Code", "");
        Assert.Equal(Marked($"Claude Code: {Marked("sign in again")}"), T.Get(alert.Title));
        Assert.Equal(Marked("Open Claude Code"), T.Said(alert.Open));
        Assert.Contains(System.Security.SecurityElement.Escape(T.Get(alert.Text)), Notifier.WindowsToast.Xml(alert), StringComparison.Ordinal);
    }

    [Fact]
    public void What_the_managers_the_import_and_a_refused_save_say_is_in_the_language()
    {
        T.Use(Language());
        Assert.Equal(Marked("Theme"), T.Get(ImportLabels.Setting("theme")));
        Assert.Equal($"gpt-6 · {Marked("Input price")}", T.Get(ImportLabels.ModelChange("gpt-6 · price.input")));
        Assert.Equal(Marked("Max output"), ModelNames.Field("maxOutput"));
        Assert.Equal(Marked("a.json changed on disk after you opened it."), T.Error(new FileChangedException("/u/a.json")));
        var why = Assert.Throws<ImportRefusedException>(() => DataImport.Plan("[]", null!));
        Assert.StartsWith("⟦", T.Error(why), StringComparison.Ordinal);
        Assert.Equal(Marked("Global instructions"), SetupSyncView.RowName(SetupCompare.Instructions, "Global instructions"));
    }

    [Fact]
    public void Providers_routes_and_font_weights_are_named_in_the_language()
    {
        T.Use(Language());
        Assert.Equal("OpenAI", ModelNames.Provider("openai"));
        Assert.Equal(Marked("Local"), ModelNames.Provider(Providers.Local));
        Assert.Equal(Marked("through Bedrock"), T.Get(Providers.RouteOf("bedrock/x")!.Label));
        Assert.Equal(Marked($"{Marked("Bold")} (700)"), T.Get(FontWeights.Label(700)));
        Assert.Equal(Marked("Body"), FontNames.Label(FontRoles.Body));
    }

    [Fact]
    public void Dates_use_the_names_of_the_language_and_a_list_of_the_wrong_length_is_left_out()
    {
        var at = new DateTime(2026, 3, 4, 5, 6, 0, DateTimeKind.Local);
        Assert.Equal("Mar 4 05:06", TimeText.Of(at, at.AddDays(9)));
        T.Use(Language());
        Assert.Equal("m3 4 05:06", TimeText.Of(at, at.AddDays(9)));
        Assert.Equal("m3 4, 2026", TimeText.Of(at, at.AddYears(1)));
        Assert.Equal(Marked("3 h ago"), TimeText.Of(at, at.AddHours(3)));
        T.Use(new("de", "Test", "Test", [], new Dictionary<string, LanguageText> { ["date.dayTime"] = new("%") }));
        Assert.Equal("Mar 4 05:06", TimeText.Of(at, at.AddDays(9)));   // a pattern that cannot be read: the English one
    }
}
