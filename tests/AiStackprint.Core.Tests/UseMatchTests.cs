// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Globalization;
using System.Text;
using System.Text.Json;

using AiStackprint.Models;
using AiStackprint.Services;

using Xunit;

namespace AiStackprint.Core.Tests;

/// <summary>Agents, servers and hooks read from session logs, and each use given to what is on this computer: commands, agents, servers, plugins, hooks.</summary>
public sealed class UseMatchTests : IDisposable
{
    private static readonly DateTime _now = new(2026, 12, 27, 12, 30, 0, DateTimeKind.Local);
    private static readonly DateOnly _today = DateOnly.FromDateTime(_now);
    private readonly string _dir = Directory.CreateTempSubdirectory("use-match-").FullName;

    public void Dispose() => Directory.Delete(_dir, true);

    private static string Time(int minutesAgo) => _now.AddMinutes(-minutesAgo).ToUniversalTime().ToString("O", CultureInfo.InvariantCulture);

    private static string Tool(string id, string name, object input) =>
        JsonSerializer.Serialize(new { type = "assistant", timestamp = Time(5), cwd = "/work/shop", message = new { content = new object[] { new { type = "tool_use", id, name, input } } } });

    private static string HookLine(string uuid, string ev, string command, int minutesAgo, string type = "hook_success", int exitCode = 0, string stderr = "", string session = "s1", int? ms = null) => JsonSerializer.Serialize(new
    {
        type = "attachment",
        uuid,
        timestamp = Time(minutesAgo),
        sessionId = session,
        cwd = "/work/shop",
        attachment = new { type, hookEvent = ev, hookName = ev + ":Bash", command, exitCode, stderr, stdout = "", durationMs = ms }
    });

    private static List<ItemUse> Parse(ILogParser p, params string[] lines) => p.Uses(lines.Select(l => (ReadOnlyMemory<byte>)Encoding.UTF8.GetBytes(l)), new UseCursor());

    private string Log(string name, params string[] lines)
    {
        var path = Path.Combine(_dir, name + ".jsonl");
        File.WriteAllText(path, string.Join('\n', lines) + "\n");
        File.SetLastWriteTime(path, _now);
        return path;
    }

    private ItemUses Read() => ItemUseReader.Read(
        new() { Id = "demo", Name = "Demo", Logs = { new LogSource { Path = _dir, Pattern = "*.jsonl", Format = "claude-session" } } }, [], null, _now, TestContext.Current.CancellationToken);

    private static Dictionary<string, ItemUses> Logged(params ItemUse[] uses) =>
        new() { ["demo"] = new(uses, _today.AddDays(-89), new HashSet<DateOnly>(), false) { Kinds = new ClaudeSessionParser().UseKinds } };

    private static ItemUse Use(string kind, string name, string project = "shop", int count = 1) => new(_today, kind, name, project, count);

    private static Item Part(string kind, string name, string? project = null, string? plugin = null, string app = "demo") =>
        new(kind, name, "", "Demo", project == null ? "User" : "Project", name + ".md") { App = app, Project = project, Plugin = plugin };

    private static McpServer Server(string name, string? plugin = null, string? project = null, string kind = "MCP", string[]? apps = null) =>
        new(name, "npx", "f.json", null, false) { Apps = [.. apps ?? ["demo"]], Level = project == null ? "User" : "Project", Project = project, Plugin = plugin, Kind = kind };

    private static Hook HookOf(string ev, string what, string? project = null) => new(ev, null, what, "command", "settings.json") { Apps = ["demo"], Level = project == null ? "User" : "Project", Project = project };

    [Fact]
    public void Claude_logs_name_the_agents_started_and_the_server_tools_called()
    {
        var uses = Parse(new ClaudeSessionParser(),
            Tool("a", "Agent", new { subagent_type = "kit:reviewer" }), Tool("b", "Task", new { prompt = "x" }),
            Tool("c", "mcp__plugin_kit_docs__get__page", new { }), Tool("d", "Bash", new { command = "echo \"mcp__x__y\"" }));
        Assert.Equal([("agent", "kit:reviewer"), ("agent", "general-purpose"), ("server", "plugin_kit_docs/get__page")], uses.Select(u => (u.Kind, u.Name)));
    }

    [Fact]
    public void Codex_logs_name_a_servers_tool_called_by_itself_or_in_a_script_once_per_script()
    {
        static string Line(object payload) => JsonSerializer.Serialize(new { timestamp = Time(5), type = "response_item", payload });
        var uses = Parse(new CodexSessionParser(),
            JsonSerializer.Serialize(new { timestamp = Time(9), type = "session_meta", payload = new { cwd = "/work/notes" } }),
            Line(new { type = "function_call", name = "grep", @namespace = "mcp__search", call_id = "1", arguments = "{}" }),
            Line(new { type = "custom_tool_call", name = "exec", call_id = "2", input = "await tools.mcp__search__grep({}); await tools.mcp__search__grep({}); await tools.mcp__search__glob({})" }));
        Assert.Equal(["search/grep", "search/grep", "search/glob"], uses.Select(u => u.Name));
        Assert.All(uses, u => Assert.Equal((ItemUse.Server, "notes"), (u.Kind, u.Project)));
    }

    [Fact]
    public void Hook_runs_are_summed_and_a_blocked_tool_is_not_a_failure()
    {
        var uses = Parse(new ClaudeSessionParser(),
            HookLine("1", "Stop", "lint.sh", 9), HookLine("2", "Stop", "lint.sh", 8, "hook_non_blocking_error", 1), HookLine("2", "Stop", "lint.sh", 8, "hook_non_blocking_error", 1),
            HookLine("3", "PreToolUse", "guard.sh", 7, "hook_blocking_error", 2), HookLine("4", "Stop", "command hook 2", 6));
        Assert.Equal(
            [("hook", "Stop", "lint.sh", 2), ("hook-failed", "Stop", "lint.sh", 1), ("hook", "PreToolUse", "guard.sh", 1), ("hook", "Stop", "", 1)],
            uses.Select(u => (u.Kind, u.HookParts.Event, u.HookParts.Command, u.Count)));
    }

    [Fact]
    public void A_secret_in_a_hooks_command_is_not_kept() =>
        Assert.DoesNotContain("sk-ant-REDACTED", Assert.Single(Parse(new ClaudeSessionParser(), HookLine("1", "Stop", "send --token=sk-ant-REDACTED", 1))).Name, StringComparison.Ordinal);

    [Fact]
    public void Hook_runs_count_once_in_a_continued_session_and_in_a_log_that_grew()
    {
        string a = HookLine("1", "Stop", "lint.sh", 20), b = HookLine("2", "Stop", "lint.sh", 19), c = HookLine("3", "Stop", "lint.sh", 18);
        int Runs() => Read().Uses.Where(u => u.Kind == ItemUse.Hook).Sum(u => u.Count);
        Log("one", a, b);
        Log("two", a, b, c);   // the old lines, with the first session's id
        Assert.Equal(3, Runs());

        Log("two", a, b, c, HookLine("4", "Stop", "lint.sh", 1));   // the same hour
        Assert.Equal(4, Runs());
    }

    [Fact]
    public void Hook_time_adds_up_once_per_run_and_stays_in_the_archive()
    {
        string a = HookLine("1", "Stop", "lint.sh", 20, ms: 300), b = HookLine("2", "Stop", "lint.sh", 19), c = HookLine("3", "Stop", "lint.sh", 18, "hook_non_blocking_error", 1, ms: 1500);
        static UseTime? Took(IEnumerable<ItemUse> uses) => new UseHistory(_today, [.. uses.Where(u => u.Kind == ItemUse.Hook)], false).Time(_today);
        Log("one", a, b);
        Log("two", a, b, c);
        Assert.Equal(new UseTime(1800, 2, 1500), Took(Read().Uses));   // the run without a time is not in the average
        Assert.Equal(900, Took(Read().Uses)!.Average);
        Log("two", a, b, c, HookLine("4", "Stop", "lint.sh", 1, ms: 200));
        Assert.Equal(new UseTime(2000, 3, 1500), Took(Read().Uses));

        var folder = Path.Combine(_dir, "usage");
        new UsageArchive(folder, () => 90, () => _now).ApplyUses("demo", Read().Uses.ToList(), _today, _now);
        Assert.Equal(new UseTime(2000, 3, 1500), Took(new UsageArchive(folder, () => 90, () => _now).ApplyUses("demo", [], _today, _now).Uses));
        Assert.Null(Took([Use(ItemUse.Hook, ItemUse.HookName("Stop", "x"))]));
    }

    [Fact]
    public void A_command_counts_when_typed_or_started_by_the_agent_and_an_agent_of_the_project_comes_first()
    {
        Item ship = Part("Command", "ship"), kit = Part("Command", "ship", plugin: "kit@market");
        var commands = UseMatch.Items([ship, kit], Logged(Use(ItemUse.Command, "ship"), Use(ItemUse.Skill, "ship"), Use(ItemUse.Command, "kit:ship")));
        Assert.Equal((2, 1), (commands[ship].Count(_today), commands[kit].Count(_today)));

        Item mine = Part("Agent", "reviewer"), shop = Part("Agent", "reviewer", "/work/shop"), quiet = Part("Agent", "reviewer", app: "quiet");
        var agents = UseMatch.Items([mine, shop, quiet], Logged(Use(ItemUse.Agent, "reviewer"), Use(ItemUse.Agent, "reviewer", "blog", 3)));
        Assert.Equal((3, 1, false), (agents[mine].Count(_today), agents[shop].Count(_today), agents[quiet].Known));
    }

    [Fact]
    public void A_server_is_found_by_the_name_in_its_tools_and_a_language_server_or_one_another_app_may_have_used_is_not_known()
    {
        McpServer own = Server("My docs"), plug = Server("docs", "kit@market"), lsp = Server("gopls", kind: "LSP"), idle = Server("idle"), shared = Server("shared", apps: ["demo", "quiet"]);
        var got = UseMatch.Servers([own, plug, lsp, idle, shared], Logged(Use(ItemUse.Server, "My_docs/find"), Use(ItemUse.Server, "plugin_kit_docs/find", count: 2)));
        Assert.Equal((1, 2, 0), (got[own].Count(_today), got[plug].Count(_today), got[idle].Count(_today)));
        Assert.Equal((false, true, false), (got[lsp].Known, got[idle].Known, got[shared].Known));
    }

    [Fact]
    public void A_plugin_adds_up_its_parts_and_one_with_hooks_only_is_not_known()
    {
        Item kit = Part("Plugin", "kit@market"), hooks = Part("Plugin", "guard@market"), skill = Part("Skill", "pdf", plugin: "kit@market"), command = Part("Command", "pdf", plugin: "kit@market");
        var logs = Logged(Use(ItemUse.Skill, "kit:pdf"), Use(ItemUse.Server, "plugin_kit_docs/find", count: 2));
        var parts = UseMatch.Items([skill], logs).Concat(UseMatch.Items([command], logs)).ToDictionary();
        var got = UseMatch.Plugins([kit, hooks], parts, UseMatch.Servers([Server("docs", "kit@market")], logs));
        Assert.Equal(3, got[kit].Count(_today));   // the skill and the command of one name: the use counts once
        Assert.False(got[hooks].Known);
    }

    [Fact]
    public void A_run_without_a_command_is_only_given_to_a_hook_alone_on_its_event()
    {
        Hook alone = HookOf("SessionStart", "hello.sh"), one = HookOf("Stop", "a.sh"), two = HookOf("Stop", "b.sh"), other = HookOf("Stop", "c.sh", "/work/blog");
        var (hooks, all) = UseMatch.Hooks([alone, one, two, other], Logged(
            Use(ItemUse.Hook, ItemUse.HookName("SessionStart", "")), Use(ItemUse.Hook, ItemUse.HookName("Stop", ""), count: 4),
            Use(ItemUse.Hook, ItemUse.HookName("Stop", "a.sh"), count: 2), Use(ItemUse.HookFailed, ItemUse.HookName("Stop", "a.sh"), count: 2), Use(ItemUse.Hook, ItemUse.HookName("Stop", "removed.sh"))));

        Assert.Equal((1, false), (hooks[alone].Runs.Count(_today), hooks[alone].AtLeast(_today)));
        Assert.Equal((2, true, true), (hooks[one].Runs.Count(_today), hooks[one].AtLeast(_today), hooks[one].FailsEveryTime(_today)));
        Assert.False(hooks[two].KnownFrom(_today));
        Assert.Equal((true, 0), (hooks[other].KnownFrom(_today), hooks[other].Runs.Count(_today)));   // its project had no session
        Assert.Equal(7, all.Where(u => u.Kind == ItemUse.Hook).Sum(u => u.Count));   // each run once, not once per hook
    }

    [Fact]
    public void The_last_error_of_a_hook_is_read_from_its_log()
    {
        var path = Log("one", HookLine("1", "Stop", "a.sh", 9, "hook_non_blocking_error", 1, "old"), HookLine("2", "Stop", "a.sh", 8, "hook_non_blocking_error", 49, "Python was not found"),
            HookLine("3", "Stop", "b.sh", 7, "hook_non_blocking_error", 2, "other"), HookLine("4", "Stop", "a.sh", 6));
        var error = HookError.Last(path, "Stop", ["a.sh"]);
        Assert.Equal((49, "Python was not found"), (error!.ExitCode, error.Output));
        Assert.Null(HookError.Last(path, "SessionStart", ["a.sh"]));
    }
}
