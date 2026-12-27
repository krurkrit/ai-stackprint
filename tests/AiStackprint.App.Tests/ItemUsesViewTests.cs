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

/// <summary>The Usage tab of the Plugins, Servers, Agents, Commands and Hooks pages (the Skills page: <see cref="SkillUsesViewTests"/>).</summary>
public sealed class ItemUsesViewTests : IDisposable
{
    private static readonly string? _out = Environment.GetEnvironmentVariable("STACKPRINT_SHOTS");
    private readonly FakeHome _home = new();
    private int _ids;

    public void Dispose() => _home.Dispose();

    private static string Time(int daysAgo) => DateTime.Today.AddDays(-daysAgo).AddSeconds(1).ToUniversalTime().ToString("O", CultureInfo.InvariantCulture);

    private string Tool(string name, object input, int daysAgo) => JsonSerializer.Serialize(new
    {
        type = "assistant",
        timestamp = Time(daysAgo),
        cwd = "/work/shop",
        message = new { content = new object[] { new { type = "tool_use", id = "t" + _ids++, name, input } } }
    });

    private string HookRun(string ev, string command, int daysAgo, int exitCode = 0, int ms = 250) => JsonSerializer.Serialize(new
    {
        type = "attachment",
        uuid = "h" + _ids++,
        timestamp = Time(daysAgo),
        sessionId = "s",
        cwd = "/work/shop",
        attachment = new { type = exitCode == 0 ? "hook_success" : "hook_non_blocking_error", hookEvent = ev, command, exitCode, stderr = exitCode == 0 ? "" : "Python was not found", durationMs = ms }
    });

    private AppState State()
    {
        var logs = Path.Combine(_home.Root, ".demo", "logs");
        void Log(string name, int daysAgo, params string[] lines)
        {
            _home.Write($".demo/logs/{name}.jsonl", string.Join('\n', lines) + "\n");
            File.SetLastWriteTime(Path.Combine(logs, name + ".jsonl"), DateTime.Today.AddDays(-daysAgo).AddSeconds(2));
        }

        Log("old", 95, Tool("Agent", new { subagent_type = "reviewer" }, 95));
        Log("a", 12, Tool("Agent", new { subagent_type = "reviewer" }, 12), Tool("mcp__docs__find", new { }, 12), Tool("Skill", new { skill = "kit:pdf" }, 12));
        Log("b", 0, Tool("Agent", new { subagent_type = "kit:tester" }, 0), Tool("mcp__docs__find", new { }, 0), Tool("mcp__docs__read", new { }, 0), Tool("mcp__plugin_kit_web__open", new { }, 0), Tool("Skill", new { skill = "ship" }, 0),
            HookRun("Stop", "python3 trace.py", 0, 49), HookRun("Stop", "python3 trace.py", 0, 49), HookRun("PreToolUse", "guard.sh", 0, ms: 16000), HookRun("PreToolUse", "command hook", 0));

        Item Of(string kind, string name, string app = "demo", string? plugin = null) =>
            new(kind, name, $"About {name}", app, "User", Path.Combine(_home.Root, ".demo", kind, name + ".md")) { App = app, Plugin = plugin };
        static McpServer Server(string name, string? plugin = null, string kind = "MCP") => new(name, "npx -y " + name, "/u/.demo.json", null, false) { Apps = ["demo"], Level = "User", Plugin = plugin, Kind = kind };
        static Hook HookOf(string ev, string what) => new(ev, null, what, "command", "/u/settings.json") { Apps = ["demo"], Level = "User" };
        return new AppState
        {
            Defs = [new AppDefinition { Id = "demo", Name = "Demo App", Logs = { new LogSource { Path = logs, Pattern = "*.jsonl", Format = "claude-session" } } }, new AppDefinition { Id = "quiet", Name = "Quiet App" }],
            Apps = [new("demo", "Demo App", "agent", null, true, null), new("quiet", "Quiet App", "agent", null, true, null)],
            Items =
            [
                Of("Agent", "reviewer"), Of("Agent", "tester", plugin: "kit@market"), Of("Agent", "planner"), Of("Agent", "other", "quiet"),
                Of("Command", "ship"), Of("Command", "tidy"), Of("Skill", "pdf", plugin: "kit@market"),
                Of("Plugin", "kit@market") with { Provides = ["skills", "agents", "mcp"] }, Of("Plugin", "guard@market") with { Provides = ["hooks"] }
            ],
            Mcp = [Server("docs"), Server("idle"), Server("web", "kit@market"), Server("gopls", kind: "LSP")],
            Hooks = [HookOf("Stop", "python3 trace.py"), HookOf("PreToolUse", "guard.sh"), HookOf("PreToolUse", "log.sh"), HookOf("SessionStart", "hello.sh")]
        };
    }

    private static Window Open(AppState s, string page)
    {
        var w = new Window { Width = 1500, Height = 1000 };
        Func<Control>? build = null;
        Ctx? x = null;
        x = new Ctx(s, w, v =>
        {
            x!.Item = ItemBrowser.Split(v).Item;
            w.Content = build!();
        }, () => { });
        build = page switch
        {
            "Mcp" => new McpView(x).Build,
            "Hooks" => new HooksView(x).Build,
            _ => new LibraryView(x, page).Build
        };
        w.Content = build();
        w.Show();
        Assert.DoesNotContain("Use by day", Ui.Texts(w));
        Ui.ClickText(w, "Usage");
        Ui.WaitUntil(() => Ui.Texts(w).Contains("90 days") && Ui.Texts(w).Contains("Today"));
        Shot(w, "uses-" + page);
        return w;
    }

    private static void Shot(Window w, string name)
    {
        if (_out != null)
        {
            Directory.CreateDirectory(_out);
            Ui.SaveFrame(w, Path.Combine(_out, name + ".png"));
        }
    }

    private static string Total(Window w, string label) => w.GetVisualDescendants().OfType<StackPanel>().Where(p => p.Children is [TextBlock, TextBlock { Text: var t }] && t == label).Select(p => ((TextBlock)p.Children[0]).Text!).First();

    [AvaloniaFact]
    public void Agents_show_their_runs()
    {
        var w = Open(State(), "Agent");
        Assert.Equal(("2", "2", "1", "1"), (Total(w, "Total runs"), Total(w, "Agents used"), Total(w, "Agents not used"), Total(w, "Not known")));
        Assert.Contains("12 days ago", Ui.Texts(w));
        Assert.Empty(Ui.Buttons(w, "Remove unused"));   // skills only
    }

    [AvaloniaFact]
    public void Commands_show_their_uses_and_open_on_their_own_usage()
    {
        var w = Open(State(), "Command");
        Assert.Equal(("1", "1", "1"), (Total(w, "Total uses"), Total(w, "Commands used"), Total(w, "Commands not used")));
        Ui.ClickText(w, "ship", 1);
        Ui.WaitUntil(() => Ui.Texts(w).Contains("By project"));
        Assert.Contains("shop", Ui.Texts(w));
    }

    [AvaloniaFact]
    public void Plugins_add_up_what_they_bring()
    {
        var w = Open(State(), "Plugin");
        Assert.Equal(("3", "1", "1"), (Total(w, "Total uses"), Total(w, "Plugins used"), Total(w, "Not known")));   // a skill, an agent and a server's tool; the other has hooks only
        Assert.DoesNotContain("Adds", Ui.Texts(w));   // on the plugin's own page
    }

    [AvaloniaFact]
    public void Servers_show_calls_and_how_many_tools_and_the_used_filter_narrows_them()
    {
        var w = Open(State(), "Mcp");
        Assert.Equal(("4", "2", "1", "1"), (Total(w, "Total calls"), Total(w, "Servers used"), Total(w, "Servers not used"), Total(w, "Not known")));
        Ui.FilterOnly(w, "Used", UseCells.NotUsed);
        Ui.WaitUntil(() => Ui.Summary(w).Contains("1 of 4", StringComparison.Ordinal));
        Ui.ClickText(w, "List");
        Ui.WaitUntil(() => !Ui.Texts(w).Contains("Use by day"));
        Assert.Contains("docs", Ui.Texts(w));   // the filter is the Usage tab's
    }

    [AvaloniaFact]
    public void Hooks_show_runs_and_failures_and_never_say_not_used()
    {
        var w = Open(State(), "Hooks");
        Assert.Equal(("4", "2", "1", "1"), (Total(w, "Total runs"), Total(w, "Failed"), Total(w, "Fails every time"), Total(w, "Not known")));
        var texts = Ui.Texts(w);
        Assert.Contains("2 (100%)", texts);
        Assert.Contains("at least 1", texts);
        Assert.DoesNotContain("Runs", texts.SkipWhile(t => t != "Last run"));   // no column for the command: it is on List
        Assert.Contains("guard.sh", texts);   // two hooks on PreToolUse: told apart by it
        Assert.DoesNotContain("python3 trace.py", texts);   // the only one on Stop
        Assert.DoesNotContain("Not used", texts);
        Ui.Click(Ui.Button(w, "Last error"));
        Ui.WaitUntil(() => w.OwnedWindows.Any(d => Ui.Texts(d).Exists(t => t.Contains("exit code 49", StringComparison.Ordinal))));
        Assert.Contains("Python was not found", Ui.Texts(w.OwnedWindows[0]));
        Shot(w.OwnedWindows[0], "uses-hook-error");
    }

    [AvaloniaFact]
    public void The_time_view_shows_how_long_hooks_took_and_is_remembered()
    {
        var s = State();
        var w = Open(s, "Hooks");
        Assert.Contains("250 ms", Ui.Texts(w));   // the columns are there in both views
        Ui.ClickText(w, "Time");
        Ui.WaitUntil(() => Ui.Texts(w).Contains("Slowest run"));
        Assert.Equal(("17 s", "4.2 s", "16 s"), (Total(w, "Total time"), Total(w, "Average time"), Total(w, "Slowest run")));   // 2 × 250 ms, 16 s and one of an unnamed hook
        Assert.True(s.State.HookTime);
        var texts = Ui.Texts(w);
        Assert.True(texts.LastIndexOf("PreToolUse") > texts.LastIndexOf("Stop") && texts.IndexOf("guard.sh") < texts.LastIndexOf("Stop"), "the most time first");
        Shot(w, "uses-Hooks-time");
        Ui.ClickText(w, "Runs");
        Ui.WaitUntil(() => Ui.Texts(w).Contains("Fails every time"));
        Assert.False(s.State.HookTime);
    }

    [AvaloniaTheory]
    [InlineData(0, "0 ms")]
    [InlineData(999, "999 ms")]
    [InlineData(1880, "1.9 s")]
    [InlineData(59400, "59 s")]
    [InlineData(59600, "1 min")]
    [InlineData(3599000, "1 h 0 min")]
    [InlineData(15870000, "4 h 24 min")]
    public void Times_are_short(long ms, string text) => Assert.Equal(text, UseTimes.Text(ms));
}
