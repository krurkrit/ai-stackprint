// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Globalization;
using System.Text.Json;

using AiStackprint.Models;
using AiStackprint.Services;
using AiStackprint.Ui;

using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Styling;
using Avalonia.VisualTree;

using Xunit;

namespace AiStackprint.App.Tests;

/// <summary>The Dashboard's Last 7 days card: its five columns, projects that were never added, the first week, and a narrow window.</summary>
public sealed class WeekCardTests : IDisposable
{
    private static readonly string? _out = Environment.GetEnvironmentVariable("STACKPRINT_SHOTS");
    private readonly FakeHome _home = new();
    private readonly List<string> _went = [];
    private int _ids;

    public void Dispose() => _home.Dispose();

    private static DateOnly Today => DateOnly.FromDateTime(DateTime.Today);

    private string Line(int daysAgo, long tokens, string cwd = "/work/shop", params (string Name, object Input)[] tools) => JsonSerializer.Serialize(new
    {
        type = "assistant",
        timestamp = DateTime.Today.AddDays(-daysAgo).AddSeconds(1).ToUniversalTime().ToString("O", CultureInfo.InvariantCulture),
        cwd,
        message = new
        {
            id = "m" + ++_ids,
            role = "assistant",
            model = "claude-opus-5-5",
            content = tools.Select(t => new { type = "tool_use", id = "t" + ++_ids, name = t.Name, input = t.Input }),
            usage = new { input_tokens = tokens, output_tokens = 0 }
        }
    });

    private string HookRun() => JsonSerializer.Serialize(new
    {
        type = "attachment",
        uuid = "h" + ++_ids,
        timestamp = DateTime.Today.AddSeconds(1).ToUniversalTime().ToString("O", CultureInfo.InvariantCulture),
        sessionId = "s",
        cwd = "/work/shop",
        attachment = new { type = "hook_non_blocking_error", hookEvent = "Stop", command = "python3 trace.py", exitCode = 49, stderr = "no", durationMs = 9 }
    });

    private void Log(int daysAgo, params string[] lines)
    {
        _home.Write($".demo/logs/{daysAgo}.jsonl", string.Join('\n', lines) + "\n");
        File.SetLastWriteTime(Path.Combine(_home.Root, ".demo", "logs", daysAgo + ".jsonl"), DateTime.Today.AddDays(-daysAgo).AddSeconds(2));
    }

    private Item Of(string kind, string name) => new(kind, name, "", "", "User", Path.Combine(_home.Root, ".demo", kind, name + ".md")) { App = "demo" };

    private AppState State(bool twoWeeks, string other = "/work/docs")
    {
        foreach (var (ago, millions) in new[] { (13, 22), (12, 19), (11, 24), (10, 21), (9, 9), (8, 4), (7, 17) }.Where(_ => twoWeeks))
        {
            Log(ago, Line(ago, millions * 1_000_000));
        }

        foreach (var (ago, millions) in new[] { (6, 18), (5, 31), (4, 26), (3, 40), (2, 6) })
        {
            Log(ago, Line(ago, millions * 1_000_000, ago == 3 ? other : other == "" ? "" : "/work/shop"));
        }

        Log(0, [Line(0, 22_000_000, other == "" ? "" : "/work/shop", [.. Enumerable.Repeat<(string, object)>(("Skill", new { skill = "code-review" }), 31), .. Enumerable.Repeat<(string, object)>(("Skill", new { skill = "release-notes" }), 12), ("Skill", new { skill = "tidy" }),
            .. Enumerable.Repeat<(string, object)>(("mcp__github__find", new { }), 48), ("Agent", new { subagent_type = "reviewer" })]), .. Enumerable.Range(0, 4).Select(_ => HookRun())]);
        return new AppState
        {
            Defs = [new AppDefinition { Id = "demo", Name = "Demo App", Logs = { new LogSource { Path = Path.Combine(_home.Root, ".demo", "logs"), Pattern = "*.jsonl", Format = "claude-session" } } }],
            Apps = [new("demo", "Demo App", "agent", null, true, null)],
            Items = [Of("Skill", "code-review"), Of("Skill", "release-notes"), Of("Skill", "tidy"), Of("Skill", "docx"), Of("Agent", "reviewer")],
            Mcp = [new McpServer("github", "github-mcp", "/u/.demo.json", null, false) { Apps = ["demo"], Level = "User" }],
            Hooks = [new Hook("Stop", null, "python3 trace.py", "command", "/u/settings.json") { Apps = ["demo"], Level = "User" }],
            Health = [new HealthIssue("Skills", "review", "demo", new Finding(Phrase.Raw("No description."))), new HealthIssue("Skills", "draw", "demo", new Finding(Phrase.Raw("The description is too long.")))],
            ProjectHealth = []
        };
    }

    /// <summary>A record that began ten days ago: since then a warning, a failing hook, two installs and a removal.</summary>
    private void Record(AppState s)
    {
        var file = WeekRecord.File;
        WeekRecord.NoteChanges(file, [], [], Today.AddDays(-10));
        WeekRecord.NoteWarnings(file, WeekRecord.Scan, s.Health.Skip(1), Today.AddDays(-10));
        WeekRecord.NoteWarnings(file, WeekRecord.Logs, [], Today.AddDays(-10));
        WeekRecord.NoteWarnings(file, WeekRecord.Scan, s.Health, Today.AddDays(-1));
        Change Of(string what, string kind, string name) => new(what, kind, name, "demo", Path.Combine(_home.Root, ".demo", kind, name + ".md"));
        WeekRecord.NoteChanges(file, [Of("Added", "Plugin", "code-tools"), Of("Removed", "MCP server", "postgres"), Of("Added", "Hook", "Stop")], [], Today.AddDays(-5));
        WeekRecord.NoteChanges(file, [Of("Added", "Skill", "docx")], [], Today.AddDays(-3));
    }

    private Window Show(AppState s, double width = 1100)
    {
        var w = new Window { Width = width, Height = 620 };
        w.Content = new Border { Padding = new(20), Child = new WeekCard(new Ctx(s, w, _went.Add, () => { }) { Open = i => _went.Add("open " + i.Name) }) };
        w.Show();
        return w;
    }

    private static void Ready(Window w) => Ui.WaitUntil(() => !w.GetVisualDescendants().Any(v => v.Classes.Contains(Ui.BusyClass) && v.IsEffectivelyVisible) && Ui.Texts(w).Contains("31") && Ui.Texts(w).Contains("sessions"));

    private static void Shot(Window w, string name)
    {
        if (_out != null)
        {
            Directory.CreateDirectory(_out);
            foreach (var theme in new[] { ThemeVariant.Light, ThemeVariant.Dark })
            {
                w.RequestedThemeVariant = theme;
                Ui.SaveFrame(w, Path.Combine(_out, $"{name}-{theme}.png"));
            }
        }
    }

    [AvaloniaFact]
    public void Two_weeks_are_compared_and_the_lists_say_what_was_used_found_and_changed()
    {
        var s = State(twoWeeks: true);
        Record(s);
        var w = Show(s);
        Ready(w);
        Shot(w, "week");
        var texts = Ui.Texts(w);

        Assert.DoesNotContain("143M", texts);   // the totals are on the Usage card
        Assert.DoesNotContain("Estimated cost", texts);
        Assert.Contains("1 fewer · used on 6 of 7 days", texts);
        Assert.Contains("Tokens by day: 23% more", texts);   // 143M beside 116M
        Assert.Contains("The 7 days before", texts);
        Assert.Equal(["code-review", "31", "release-notes", "12", "github", "48", "reviewer", "1"], texts.SkipWhile(t => t != "code-review").Take(8));
        Assert.Contains("of 6 items", texts);
        Assert.DoesNotContain("tidy", texts);   // two skills

        Assert.Contains("No description.", texts);
        Assert.Contains("Stop · python3 trace.py", texts);
        Assert.DoesNotContain("The description is too long.", texts);   // there when the record began

        Assert.Equal("docx", texts.First(t => t is "docx" or "code-tools" or "postgres"));   // the newest first
        Assert.Contains("and 1 more", texts);
        Assert.Contains("1 removed", texts);
        Assert.Equal(["shop", "docs"], texts.Where(t => t is "shop" or "docs"));   // 103M and 40M
        Assert.Contains("worked on", texts);
        Assert.Contains("1 more", texts);
        w.Close();
    }

    [AvaloniaFact]
    public void A_click_on_a_name_opens_its_page()
    {
        var s = State(twoWeeks: true);
        Record(s);
        var w = Show(s);
        Ready(w);
        foreach (var name in new[] { "code-review", "github", "docx", "Open Health" })
        {
            Ui.ClickOn(w, w.GetVisualDescendants().OfType<TextBlock>().First(t => t.Text == name));
        }

        Assert.Equal(["open code-review", "Mcp", "open docx", "Health"], _went);
        w.Close();
    }

    [AvaloniaFact]
    public void The_first_week_compares_nothing_and_says_that_the_lists_begin_now()
    {
        var w = Show(State(twoWeeks: false));
        Ready(w);
        Shot(w, "week-first");
        var texts = Ui.Texts(w);

        Assert.Contains("used on 6 of 7 days", texts);
        Assert.Contains("Tokens by day", texts);
        Assert.DoesNotContain("The 7 days before", texts);
        Assert.DoesNotContain(texts, t => t.EndsWith(" more", StringComparison.Ordinal) || t.EndsWith(" fewer", StringComparison.Ordinal));
        Assert.Contains("New warnings show here from now on.", texts);
        Assert.Contains("Changes show here from now on.", texts);
        w.Close();
    }

    [AvaloniaFact]
    public void At_the_start_it_waits_for_the_scan()
    {
        var s = State(twoWeeks: false);
        s.Checking = true;
        var w = Show(s);
        Assert.Contains("Checking for changes…", Ui.Texts(w));

        s.Checking = false;
        w.GetVisualDescendants().OfType<WeekCard>().Single().Draw();
        Ready(w);
        w.Close();
    }

    [AvaloniaFact]
    public void Without_any_project_added_the_folders_of_the_logs_show_and_a_click_opens_Projects()
    {
        var w = Show(State(twoWeeks: true));
        Ready(w);
        Shot(w, "week-no-projects");
        foreach (var name in new[] { "shop", "Add to your projects" })
        {
            Ui.ClickOn(w, w.GetVisualDescendants().OfType<TextBlock>().First(t => t.Text == name));
        }

        Assert.Equal(["Projects", "Projects"], _went);
        w.Close();
    }

    [AvaloniaFact]
    public void An_added_project_opens_its_page_and_the_link_is_gone()
    {
        var s = State(twoWeeks: true);
        s.Projects.Add("/work/shop");
        var w = Show(s);
        Ready(w);
        Ui.ClickOn(w, w.GetVisualDescendants().OfType<TextBlock>().First(t => t.Text == "shop"));
        Ui.ClickOn(w, w.GetVisualDescendants().OfType<TextBlock>().First(t => t.Text == "docs"));   // two folders: only one is added

        Assert.Equal(["Project:/work/shop", "Projects"], _went);
        Assert.DoesNotContain("Add to your projects", Ui.Texts(w));
        w.Close();
    }

    [AvaloniaFact]
    public void Logs_without_folders_say_so()
    {
        var w = Show(State(twoWeeks: false, other: ""));
        Ready(w);
        Assert.Contains("The logs do not say in which folder the apps ran.", Ui.Texts(w));
        Assert.DoesNotContain("(unknown)", Ui.Texts(w));
        w.Close();
    }

    [AvaloniaTheory]
    [InlineData(1100, 5)]
    [InlineData(700, 3)]
    [InlineData(500, 2)]
    public void A_narrow_window_puts_the_columns_on_more_rows(double width, int inFirstRow)
    {
        var w = Show(State(twoWeeks: true), width);
        Ready(w);
        Shot(w, "week-" + width);
        var columns = w.GetVisualDescendants().OfType<WeekColumns>().Single();

        Assert.Equal(5, columns.Children.Count);
        Assert.Equal(inFirstRow, columns.Children.Count(c => c.Bounds.Y == 0));
        Assert.All(columns.Children, c => Assert.True(c.Bounds.Right <= columns.Bounds.Width + 1));
        w.Close();
    }
}
