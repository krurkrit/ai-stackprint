// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Globalization;
using System.Text.Json;

using AiStackprint.Models;
using AiStackprint.Services;
using AiStackprint.Ui;

using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;

using Xunit;

namespace AiStackprint.App.Tests;

/// <summary>The Skills page says how often each skill was used: on its Usage tab the chart, the columns, the period and the Used filter; a skill's own Usage tab and Remove unused.</summary>
public sealed class SkillUsesViewTests : IDisposable
{
    private static readonly string? _out = Environment.GetEnvironmentVariable("STACKPRINT_SHOTS");
    private readonly FakeHome _home = new();
    private int _calls;

    public void Dispose() => _home.Dispose();

    private string Call(string skill, int daysAgo, string project) => JsonSerializer.Serialize(new
    {
        type = "assistant",
        timestamp = DateTime.Today.AddDays(-daysAgo).AddSeconds(1).ToUniversalTime().ToString("O", CultureInfo.InvariantCulture),
        cwd = "/work/" + project,
        message = new { content = new object[] { new { type = "tool_use", id = "t" + _calls++, name = "Skill", input = new { skill } } } }
    });

    /// <summary>One app that logs skills (docx today and 20 days ago, pdf 12 days ago, notes never) and one that does not.</summary>
    private AppState State()
    {
        foreach (var n in new[] { "docx", "pdf", "notes", "slides" })
        {
            _home.Write($".demo/skills/{n}/SKILL.md", $"---\nname: {n}\ndescription: Work with {n} files\n---\nText.\n");
        }

        void Log(string name, int daysAgo, params string[] lines)
        {
            _home.Write($".demo/logs/{name}.jsonl", string.Join('\n', lines) + "\n");
            File.SetLastWriteTime(Path.Combine(_home.Root, ".demo", "logs", name + ".jsonl"), DateTime.Today.AddDays(-daysAgo).AddSeconds(2));
        }

        Log("old", 95, Call("docx", 95, "shop"));
        Log("a", 12, Call("docx", 20, "shop"), Call("pdf", 12, "shop"));
        Log("b", 0, Call("docx", 0, "blog"), Call("docx", 0, "blog"));
        Item Skill(string name, string app) => new("Skill", name, $"Work with {name} files", app, "User", Path.Combine(_home.Root, ".demo", "skills", name, "SKILL.md")) { App = app, Invokers = ["Agent", "User"] };
        return new AppState
        {
            Defs = [new AppDefinition { Id = "demo", Name = "Demo App", Logs = { new LogSource { Path = Path.Combine(_home.Root, ".demo", "logs"), Pattern = "*.jsonl", Format = "claude-session" } } }, new AppDefinition { Id = "quiet", Name = "Quiet App" }],
            Apps = [new("demo", "Demo App", "agent", null, true, null), new("quiet", "Quiet App", "agent", null, true, null)],
            Items = [Skill("docx", "demo"), Skill("notes", "demo"), Skill("pdf", "demo"), Skill("slides", "quiet")]
        };
    }

    private static (Window Window, Ctx Ctx, LibraryView View) Open(AppState s, double width = 1500, bool usage = true)
    {
        var w = new Window { Width = width, Height = 1000 };
        LibraryView? view = null;
        Ctx? x = null;
        x = new Ctx(s, w, v =>
        {
            x!.Item = ItemBrowser.Split(v).Item;
            w.Content = view!.Build();
        }, () => { });
        view = new LibraryView(x, "Skill");
        w.Content = view.Build();
        w.Show();
        if (usage)
        {
            Ui.ClickText(w, "Usage");
            Ui.WaitUntil(() => Ui.Texts(w).Contains("Not known") && Ui.Texts(w).Contains("Today"));
        }

        return (w, x, view);
    }

    private static void Shot(Window w, string name)
    {
        if (_out != null)
        {
            Directory.CreateDirectory(_out);
            Ui.SaveFrame(w, Path.Combine(_out, name + ".png"));
        }
    }

    /// <summary>The number over a total's name on the card.</summary>
    private static string Total(Window w, string label) => w.GetVisualDescendants().OfType<StackPanel>().Where(p => p.Children is [TextBlock, TextBlock { Text: var t }] && t == label).Select(p => ((TextBlock)p.Children[0]).Text!).First();

    [AvaloniaFact]
    public void The_page_counts_the_uses_of_the_period_and_never_calls_an_unlogged_skill_unused()
    {
        var (w, x, _) = Open(State());
        Assert.Equal(("4", "2", "1", "1"), (Total(w, "Total uses"), Total(w, "Skills used"), Total(w, "Skills not used"), Total(w, "Not known")));
        Assert.Contains("12 days ago", Ui.Texts(w));
        Shot(w, "skill-uses");

        Ui.ClickText(w, "7 days");
        Ui.WaitUntil(() => Total(w, "Total uses") == "2");
        Assert.Equal(("1", "2"), (Total(w, "Skills used"), Total(w, "Skills not used")));
        Assert.Equal(7, x.S.State.UseDays);
        Assert.Contains("12 days ago", Ui.Texts(w));   // when it was last used does not depend on the period

        Ui.FilterOnly(w, "Used", UseCells.NotUsed);
        Ui.WaitUntil(() => Ui.Summary(w).Contains("2 of 4", StringComparison.Ordinal));
    }

    [AvaloniaFact]
    public void The_list_tab_is_the_plain_list_and_reads_no_logs_and_the_tab_is_remembered()
    {
        var (w, x, view) = Open(State(), usage: false);
        var texts = Ui.Texts(w);
        Assert.Contains("Path", texts);
        Assert.Contains("Source", texts);
        Assert.DoesNotContain("Last used", texts);
        Assert.DoesNotContain("Use by day", texts);
        Assert.False(File.Exists(Path.Combine(DataFolder.Cache, "item-uses.json")));
        Shot(w, "skill-uses-list");

        Ui.ClickText(w, "Usage");
        Ui.WaitUntil(() => Ui.Texts(w).Contains("Use by day"));
        Assert.DoesNotContain("Path", Ui.Texts(w));
        Assert.Contains("Skill", x.S.State.UseTabs);
        view.Leave();
        w.Content = view.Build();
        Ui.WaitUntil(() => Ui.Texts(w).Contains("Use by day"));

        Ui.ClickText(w, "List");
        Ui.WaitUntil(() => Ui.Texts(w).Contains("Path"));
        Assert.Empty(x.S.State.UseTabs);
    }

    [AvaloniaFact]
    public void The_used_filter_does_not_touch_the_list_tab_and_is_kept_for_the_usage_tab()
    {
        var (w, _, _) = Open(State());
        Ui.FilterOnly(w, "Used", UseCells.NotUsed);
        Ui.WaitUntil(() => Ui.Summary(w).Contains("1 of 4", StringComparison.Ordinal));
        Ui.ClickText(w, "List");
        Ui.WaitUntil(() => Ui.Texts(w).Contains("Path"));
        Assert.DoesNotContain("1 of 4", Ui.Summary(w), StringComparison.Ordinal);
        Assert.Contains("docx", Ui.Texts(w));
        Ui.ClickText(w, "Usage");
        Ui.WaitUntil(() => Ui.Summary(w).Contains("1 of 4", StringComparison.Ordinal));
    }

    [AvaloniaFact]
    public void A_link_from_another_page_opens_the_list_tab()
    {
        var (w, _, view) = Open(State());
        view.Filter(null, "docx");
        w.Content = view.Build();
        Ui.WaitUntil(() => Ui.Texts(w).Contains("Path"));
        Assert.DoesNotContain("Use by day", Ui.Texts(w));
    }

    [AvaloniaFact]
    public void The_usage_list_has_no_app_or_level_but_says_where_skills_of_the_same_name_are()
    {
        var s = State();
        s.Items.Add(s.Items[0] with { App = "quiet", Source = "Quiet App", Path = Path.Combine(_home.Root, ".quiet", "skills", "docx", "SKILL.md") });
        var (w, _, _) = Open(s, 900);
        var texts = Ui.Texts(w);
        Assert.DoesNotContain("Level", texts);
        Assert.Contains("Demo App · User", texts);
        Assert.Contains("Quiet App · User", texts);
        Assert.Single(texts, t => t == "Demo App · User");   // pdf and notes are there once: only their names
        Assert.Contains("Trend", texts);
        Shot(w, "skill-uses-narrow");
    }

    [AvaloniaFact]
    public void A_skill_clicked_on_the_usage_tab_opens_its_own_usage_by_project()
    {
        var (w, _, _) = Open(State());
        Ui.ClickText(w, "docx", 1);
        Ui.WaitUntil(() => Ui.Texts(w).Contains("By project"));
        var texts = Ui.Texts(w);
        Assert.Contains("blog", texts);
        Assert.Contains("shop", texts);
        Assert.Equal("3", Total(w, "Total uses"));
        Assert.Equal(2, Ui.Buttons(w, "Last session").Count);
        Shot(w, "skill-uses-item");
        Ui.ClickText(w, "Details");
        Ui.WaitUntil(() => Ui.Texts(w).Contains("Description"));
        Assert.DoesNotContain("By project", Ui.Texts(w));
    }

    [AvaloniaFact]
    public void Remove_unused_starts_with_nothing_ticked_and_gives_back_the_ticked()
    {
        var skills = State().Items.Take(2).ToList();
        List<Item>? got = null;
        var w = Dialogs.RemoveUnusedChoice(skills, id => id, r => got = r);
        w.Show();
        Assert.False(Ui.Button(w, "Remove").IsEnabled);
        w.GetVisualDescendants().OfType<CheckBox>().Last().IsChecked = true;
        Ui.WaitUntil(() => Ui.Buttons(w, "Remove 1 skill").Count == 1);
        Shot(w, "skill-uses-remove");
        Ui.Click(Ui.Button(w, "Remove 1 skill"));
        Assert.Equal(["notes"], got!.Select(i => i.Name));
    }
}
