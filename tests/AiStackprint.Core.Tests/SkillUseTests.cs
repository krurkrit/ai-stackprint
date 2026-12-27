// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Globalization;
using System.Text;
using System.Text.Json;

using AiStackprint.Models;
using AiStackprint.Services;

using Xunit;

namespace AiStackprint.Core.Tests;

/// <summary>How often a skill was used: read from Claude Code and Codex logs, kept after the app deletes them, and given to the skill the app started.</summary>
public sealed class SkillUseTests : IDisposable
{
    private static readonly DateTime _now = new(2026, 12, 27, 12, 0, 0, DateTimeKind.Local);
    private static readonly DateOnly _today = DateOnly.FromDateTime(_now);
    private readonly string _dir = Directory.CreateTempSubdirectory("skill-use-").FullName;

    public void Dispose() => Directory.Delete(_dir, true);

    private static string Time(int daysAgo) => _now.AddDays(-daysAgo).ToUniversalTime().ToString("O", CultureInfo.InvariantCulture);

    private static string Call(string id, string skill, int daysAgo, string cwd = "/work/shop") => JsonSerializer.Serialize(new
    {
        type = "assistant",
        timestamp = Time(daysAgo),
        cwd,
        message = new { content = new object[] { new { type = "text", text = "\"Skill\"" }, new { type = "tool_use", id, name = "Skill", input = new { skill } } } }
    });

    private static string Prompt(string id, string text, int daysAgo) =>
        JsonSerializer.Serialize(new { type = "user", uuid = id, timestamp = Time(daysAgo), cwd = "/work/shop", message = new { role = "user", content = text } },
            new JsonSerializerOptions { Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping });

    private static List<ItemUse> Parse(ILogParser p, params string[] lines)
    {
        return p.Uses(lines.Select(l => (ReadOnlyMemory<byte>)Encoding.UTF8.GetBytes(l)), new UseCursor());
    }

    private AppDefinition App(string format = "claude-session") => new() { Id = "demo", Name = "Demo", Logs = { new LogSource { Path = _dir, Pattern = "*.jsonl", Format = format } } };

    private string Log(string name, int daysAgo, params string[] lines)
    {
        var path = Path.Combine(_dir, name + ".jsonl");
        File.WriteAllText(path, string.Join('\n', lines) + "\n");
        File.SetLastWriteTime(path, _now.AddDays(-daysAgo));
        return path;
    }

    private ItemUses Read(UsageArchive? archive = null) => ItemUseReader.Read(App(), [], archive, _now, TestContext.Current.CancellationToken);

    private static Item Skill(string name, string level = "User", string? project = null, string? plugin = null, string app = "demo") =>
        new("Skill", name, "", "Demo", level, Path.Combine("skills", name, "SKILL.md")) { App = app, Project = project, Plugin = plugin };

    [Fact]
    public void Claude_counts_skill_calls_and_typed_names_but_not_quoted_ones()
    {
        var uses = Parse(new ClaudeSessionParser(),
            Call("a", "pdf", 1), Call("b", "tools:review", 1, "/work/shop/src"),
            Prompt("c", "<command-message>ship</command-message>\n<command-name>/ship</command-name>", 0),
            Prompt("d", "why does <command-name>/ship</command-name> fail?", 0));

        Assert.Equal([("skill", "pdf"), ("skill", "tools:review"), ("command", "ship")], uses.Select(u => (u.Kind, u.Name)));
        Assert.All(uses, u => Assert.Equal("shop", u.Project));   // where the session was started, not the folder of a later cd
    }

    [Fact]
    public void A_session_in_a_worktree_of_the_app_belongs_to_the_project() =>
        Assert.Equal("shop", Assert.Single(Parse(new ClaudeSessionParser(), Call("a", "pdf", 1, @"C:\work\shop\.claude\worktrees\fix-1"))).Project);

    [Fact]
    public void Codex_counts_opened_skill_files_once_per_call_and_not_patches()
    {
        static string Exec(string id, string input) => JsonSerializer.Serialize(new { timestamp = Time(1), type = "response_item", payload = new { type = "custom_tool_call", name = "exec", call_id = id, input } });
        var uses = Parse(new CodexSessionParser(),
            JsonSerializer.Serialize(new { timestamp = Time(1), type = "session_meta", payload = new { cwd = @"C:\work\notes" } }),
            Exec("1", @"cat C:\\Users\\me\\.agents\\skills\\deploy\\SKILL.md; cat C:\\Users\\me\\.agents\\skills\\deploy\\SKILL.md"),
            Exec("2", "sed -n 1,80p /home/me/.codex/plugins/cache/market/kit/1.2.0/skills/engineering/debug/SKILL.md"),
            Exec("3", "*** Begin Patch\n*** Update File: /home/me/.agents/skills/deploy/SKILL.md"),
            Exec("4", "rg --files -g SKILL.md"));

        Assert.Equal(["deploy", "kit:debug"], uses.Select(u => u.Name));
        Assert.All(uses, u => Assert.Equal("notes", u.Project));
    }

    [Fact]
    public void A_copied_session_counts_once_and_a_log_that_grew_adds_only_what_is_new()
    {
        Log("one", 1, Call("a", "pdf", 2));
        Log("two", 1, Call("a", "pdf", 2), Call("b", "pdf", 1));   // continued in a new file, with the old lines
        Assert.Equal(2, Read().Uses.Count);

        Log("two", 0, Call("a", "pdf", 2), Call("b", "pdf", 1), Call("c", "docx", 0));
        Assert.Equal(["docx", "pdf", "pdf"], Read().Uses.Select(u => u.Name).Order());
    }

    [Fact]
    public void Days_are_counted_from_the_oldest_log_left_and_the_archive_keeps_the_ones_before()
    {
        var folder = Path.Combine(_dir, "usage");
        UsageArchive Archive() => new(folder, () => 90, () => _now);
        var old = Log("old", 40, Call("a", "pdf", 41), Call("b", "pdf", 40));
        Log("new", 0, Call("c", "pdf", 0));
        Assert.Equal(_today.AddDays(-40), Read(Archive()).From);

        File.Delete(old);
        Assert.Equal(_today, Read().From);   // the logs alone know nothing of the days before
        var kept = Read(Archive());   // a new object: from the file
        Assert.Equal(_today.AddDays(-40), kept.From);   // of the day before, only this session is known
        Assert.Equal(3, kept.Uses.Sum(u => u.Count));
        Assert.Contains(_today.AddDays(-40), kept.Kept);
        Assert.DoesNotContain(_dir, File.ReadAllText(Directory.GetFiles(folder).Order().First()));   // no log file's path
    }

    [Fact]
    public void The_archive_moves_with_an_export()
    {
        var from = new UsageArchive(Path.Combine(_dir, "a"), () => 90, () => _now);
        from.Save("demo", new UsageResult([new(_today, "m", "shop", 1, 1, 0, 0, 0, 1, 0)], 1, 1, false));
        from.ApplyUses("demo", [new(_today, ItemUse.Skill, "pdf", "shop", 2)], _today, _now);

        var to = new UsageArchive(Path.Combine(_dir, "b"), () => 90, () => _now);
        to.Save("demo", UsageArchive.FromJson(from.ToJson()!)["demo"]);
        Assert.Equal(2, Assert.Single(to.ApplyUses("demo", [], _today, _now).Uses).Count);
    }

    [Fact]
    public void A_use_goes_to_the_skill_the_app_started()
    {
        Item user = Skill("review"), shop = Skill("review", "Project", "/work/shop"), only = Skill("lint", "Project", "/work/shop"), other = Skill("lint", "Project", "/work/blog"), plug = Skill("review", plugin: "kit@market"),
            unknown = Skill("review", app: "cursor");
        static ItemUse Use(string name, string project) => new(_today, ItemUse.Skill, name, project, 1);
        var byApp = new Dictionary<string, ItemUses> { ["demo"] = new([Use("review", "shop"), Use("lint", "shop"), Use("kit:review", "blog"), Use("clear", "shop")], _today.AddDays(-89), new HashSet<DateOnly>(), false) { Kinds = new HashSet<string> { ItemUse.Skill } } };

        var got = UseMatch.Items([user, shop, only, other, plug, unknown], byApp);
        Assert.Equal([1, 0, 1, 0, 1], new[] { user, shop, only, other, plug }.Select(i => got[i].Count(_today)));   // your own skill comes before a project's of the same name
        Assert.False(got[unknown].Known);
    }

    [Fact]
    public void Only_a_skill_counted_for_90_days_and_installed_before_30_is_unused()
    {
        static UseHistory Since(int days) => new(_today.AddDays(1 - days), [], false);
        var installed = _today.AddDays(-60);
        Assert.True(Since(90).Unused(_today, installed));
        Assert.False(Since(89).Unused(_today, installed));
        Assert.False(Since(90).Unused(_today, _today.AddDays(-6)));
        Assert.False(Since(90).Unused(_today, null));   // the install day cannot be read
        Assert.False(UseHistory.Unknown.Unused(_today, installed));
        Assert.False((Since(90) with { Uses = [new(_today.AddDays(-80), ItemUse.Skill, "x", "shop", 1)] }).Unused(_today, installed));
    }
}
