// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Text;

using AiStackprint.Models;
using AiStackprint.Services;

using Xunit;

namespace AiStackprint.Core.Tests;

/// <summary>Effort levels: read from both apps' logs, summed per level, and the files that set one.</summary>
public sealed class EffortTests : IDisposable
{
    private readonly string _dir = Directory.CreateTempSubdirectory("effort-").FullName;

    public void Dispose() => Directory.Delete(_dir, true);

    private static List<UsageEvent> Read(ILogParser parser, params string[] lines) => [.. parser.Usage(lines.Select(l => new ReadOnlyMemory<byte>(Encoding.UTF8.GetBytes(l))))];

    private static string Claude(string id, string more) =>
        "{\"type\":\"assistant\",\"timestamp\":\"2026-12-01T10:00:00Z\",\"cwd\":\"/w/shop\"," + more + "\"message\":{\"id\":\"" + id + "\",\"model\":\"claude-opus-5-5\",\"usage\":{\"input_tokens\":10,\"output_tokens\":5}}}";

    [Fact]
    public void Claude_writes_the_level_on_each_reply_and_older_logs_none()
    {
        var events = Read(LogParsers.Find("claude-session")!, Claude("a", "\"effort\":\"medium\","), Claude("b", "\"effort\":\"max\","), Claude("c", ""));
        Assert.Equal(["medium", "max", null], events.Select(e => e.Effort));
    }

    [Fact]
    public void Codex_says_the_level_once_per_turn_for_the_replies_after_it()
    {
        static string Count(int n) => "{\"type\":\"event_msg\",\"timestamp\":\"2026-12-01T10:0" + n + ":00Z\",\"payload\":{\"type\":\"token_count\",\"info\":{\"total_token_usage\":{\"input_tokens\":" + (n * 100) + ",\"output_tokens\":" + (n * 10) + "}}}}";
        var events = Read(LogParsers.Find("codex-session")!, """{"type":"turn_context","payload":{"model":"gpt-6","effort":"low"}}""", Count(1), Count(2), """{"type":"turn_context","payload":{"model":"gpt-6","effort":"xhigh"}}""", Count(3));
        Assert.Equal(["low", "low", "xhigh"], events.Select(e => e.Effort));
    }

    private static UsageEvent Event(string? effort, bool sub = false) => new(new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Local), "claude-opus-5-5", "p", 100, 10, 0, 0, 0, sub, Effort: effort);

    [Fact]
    public void Use_is_per_level_lowest_first_with_an_unknown_level_after_the_known_and_none_last()
    {
        var use = Effort.Use(UsageStats.Bucket([Event(null), Event("ultra"), Event("max"), Event("low"), Event("low")]));
        Assert.Equal(["low", "max", "ultra", null], use.Select(u => u.Level));
        Assert.Equal("Ultra", Effort.Name("ultra"));
        Assert.Equal((2, 220L, 20L), (use[0].Replies, use[0].Tokens, use[0].Output));
        Assert.Equal(use[0].Cost / 2, use[0].CostPerReply);
    }

    [Fact]
    public void Steps_are_the_changes_of_the_session_itself()
    {
        Assert.Equal(["medium", "max", "medium"], Effort.Steps([Event("medium"), Event("medium"), Event(null), Event("low", true), Event("max"), Event("medium")]));
    }

    private string Write(string rel, string text)
    {
        var path = Path.Combine(_dir, rel.Replace('/', Path.DirectorySeparatorChar));
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, text);
        return path;
    }

    [Fact]
    public void Settings_come_from_the_settings_files_and_front_matter_of_the_project_and_the_user()
    {
        Write(".claude/settings.json", """{ "effortLevel": "high", "modelSettings": { "claude-opus-5-5": { "effortLevel": "medium" }, "other": { "autoCompactWindow": 5 } }, "env": { "CLAUDE_CODE_EFFORT_LEVEL": "low" } }""");
        Write("shop/.claude/settings.json", """{ "effortLevel": "xhigh" }""");
        Write("shop/.claude/settings.local.json", "{ broken");
        Write(".codex/config.toml", "model = \"gpt-6\"\nmodel_reasoning_effort = \"medium\"\n[profiles.x]\nmodel_reasoning_effort = \"high\"\n");
        Write("shop/.codex/config.toml", "model_reasoning_effort = \"low\"\n");
        var skill = Write(".claude/skills/deep/SKILL.md", "---\nname: deep\neffort: max\n---\nText\n");
        var plain = Write(".claude/skills/plain/SKILL.md", "---\nname: plain\n---\nText\n");
        Item[] items = [new("Skill", "deep", "", "", "User", skill) { App = "claude-code" }, new("Skill", "plain", "", "", "User", plain) { App = "claude-code" }, new("Skill", "deep", "", "", "User", skill) { App = "codex-cli" }];
        var defs = AppCatalog.BuiltIn().Where(d => d.Id is "claude-code" or "codex-cli").ToList();

        var found = EffortSettings.Read(defs, items, Path.Combine(_dir, "shop"), _dir).Where(s => s.File.StartsWith(_dir, StringComparison.Ordinal)).ToList();
        Assert.Equal(["User low", "User medium", "User high", "Project xhigh"], found.Where(s => s.App == "claude-code" && s.Name == null).Select(s => $"{s.Level} {s.Value}"));
        Assert.Contains(found, s => s.Detail.English == "modelSettings, for claude-opus-5-5");
        Assert.Equal("Skill deep", Assert.Single(found, s => s.Name != null).Name!.English);
        Assert.Equal(["User medium", "Project low"], found.Where(s => s.App == "codex-cli").Select(s => $"{s.Level} {s.Value}"));

        Assert.DoesNotContain(EffortSettings.Read(defs, items, null, _dir), s => s.Level == "Project");
    }
}
