// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Text;
using System.Text.Json;

using AiStackprint.Models;
using AiStackprint.Services;
using Xunit;

namespace AiStackprint.Core.Tests;

/// <summary>Lines changed: the agent's successful edits in Claude Code and Codex logs, counted as a diff counts them (<see cref="LineCount"/>, <see cref="LinesChanged"/>).</summary>
public sealed class LinesChangedTests
{
    private static IEnumerable<ReadOnlyMemory<byte>> Lines(params object[] lines) =>
        lines.Select(l => (ReadOnlyMemory<byte>)Encoding.UTF8.GetBytes(l as string ?? JsonSerializer.Serialize(l)));

    private const string At = "2026-12-20T10:00:00Z";

    private static object ClaudeResult(string id, object result) => new
    {
        type = "user",
        timestamp = At,
        cwd = "/work/shop",
        message = new { role = "user", content = new object[] { new { type = "tool_result", tool_use_id = id, content = "ok" } } },
        toolUseResult = result
    };

    private static object Patch(params string[] lines) => new object[] { new { oldStart = 1, oldLines = 2, newStart = 1, newLines = 2, lines } };

    [Fact]
    public void Claude_counts_patches_and_new_files_once_and_skips_rejected_edits()
    {
        var p = new ClaudeSessionParser();
        var edits = p.Edits(Lines(
            ClaudeResult("t1", new { filePath = "/work/shop/src/orders.ts", oldString = "a", newString = "b", structuredPatch = Patch(" keep", "-old", "+new", "+more"), userModified = false }),
            ClaudeResult("t1", new { filePath = "/work/shop/src/orders.ts", structuredPatch = Patch("-old", "+new") }),   // the same result again: once
            ClaudeResult("t2", new { type = "create", filePath = "/work/shop/README.md", content = "one\ntwo\nthree\n", structuredPatch = Array.Empty<object>() }),
            ClaudeResult("t3", "The user doesn't want to proceed with this tool use. The tool use was rejected (structuredPatch)"),   // a text result: not counted
            new { type = "assistant", timestamp = At, message = new { content = "```cs\nvar x = 1;\n```" } })).ToList();   // a reply's code block: not counted

        Assert.Equal(2, edits.Count);
        Assert.Equal(("/work/shop/src/orders.ts", 2, 1, "shop"), (edits[0].File, edits[0].Added, edits[0].Removed, edits[0].Project));
        Assert.Equal((3, 0), (edits[1].Added, edits[1].Removed));   // a final line break does not add a line
        Assert.Equal(DateOnly.FromDateTime(DateTime.Parse(At, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.RoundtripKind).ToLocalTime()), edits[0].Day);
    }

    private static object CodexChange(string id, string status, object changes) => new
    {
        timestamp = At,
        type = "event_msg",
        payload = new { type = "item_completed", item = new { type = "FileChange", id, status, changes } }
    };

    [Fact]
    public void Codex_counts_completed_file_changes_by_their_kind()
    {
        var p = new CodexSessionParser();
        var edits = p.Edits(Lines(
            new { timestamp = At, type = "session_meta", payload = new { cwd = "C:\\work\\notes" } },
            CodexChange("c1", "completed", new Dictionary<string, object>
            {
                ["src/a.py"] = new { type = "add", content = "x = 1\ny = 2\n" },
                ["old.txt"] = new { type = "delete", content = "gone\n" },
                ["src/b.py"] = new { type = "update", unified_diff = "@@ -1,2 +1,3 @@\n keep\n-i = 0\n+i = 1\n++i\n" }
            }),
            CodexChange("c1", "completed", new Dictionary<string, object> { ["src/a.py"] = new { type = "add", content = "x\n" } }),   // the same item again
            CodexChange("c2", "failed", new Dictionary<string, object> { ["src/c.py"] = new { type = "add", content = "x\n" } }))).ToList();

        Assert.Equal(3, edits.Count);
        Assert.All(edits, e => Assert.Equal("notes", e.Project));
        Assert.Equal((2, 0), (edits.Single(e => e.File == "src/a.py").Added, edits.Single(e => e.File == "src/a.py").Removed));
        Assert.Equal((0, 1), (edits.Single(e => e.File == "old.txt").Added, edits.Single(e => e.File == "old.txt").Removed));
        Assert.Equal((2, 1), (edits.Single(e => e.File == "src/b.py").Added, edits.Single(e => e.File == "src/b.py").Removed));   // "++i" is an added line
    }

    [Fact]
    public void A_usage_read_keeps_each_sessions_edits_with_its_log_file()
    {
        var dir = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "lines-" + Guid.NewGuid().ToString("N"))).FullName;
        try
        {
            var path = Path.Combine(dir, "s.jsonl");
            var reply = new
            {
                type = "assistant",
                timestamp = At,
                cwd = "/work/shop",
                message = new
                {
                    id = "m1",
                    role = "assistant",
                    model = "claude-sonnet-4-5",
                    content = new object[] { new { type = "text", text = "Done." } },
                    usage = new { input_tokens = 10, output_tokens = 5 }
                }
            };
            File.WriteAllLines(path, [JsonSerializer.Serialize(reply),
                JsonSerializer.Serialize(ClaudeResult("t1", new { filePath = "/work/shop/a.cs", structuredPatch = Patch("+x", "+y", "-z") }))]);
            var info = new FileInfo(path);
            var r = UsageStats.Compute([new LogFile("claude", "Sessions", path, info.Length, info.LastWriteTime, null, "claude-session")], DateTime.MinValue,
                TestContext.Current.CancellationToken);

            var e = Assert.Single(r.Edits!);
            Assert.Equal((path, "/work/shop/a.cs", 2, 1), (e.Session, e.File, e.Added, e.Removed));
        }
        finally
        {
            Directory.Delete(dir, true);
        }
    }

    [Theory]
    [InlineData("src/Orders.cs", LineCount.Code)]
    [InlineData("C:\\app\\main.TS", LineCount.Code)]
    [InlineData("Dockerfile", LineCount.Code)]
    [InlineData("docs/guide.md", LineCount.Docs)]
    [InlineData("appsettings.json", LineCount.Config)]
    [InlineData(".gitignore", LineCount.Config)]
    [InlineData("LICENSE", LineCount.Other)]
    [InlineData("logo.png", LineCount.Other)]
    public void A_files_kind_comes_from_its_extension(string path, string kind) => Assert.Equal(kind, LineCount.KindOf(path));

    [Fact]
    public void A_diffs_file_headers_are_not_counted()
    {
        Assert.Equal((1, 1), LineCount.Diff("--- a/x\n+++ b/x\n@@ -1 +1 @@\n-a\n+b\n"));
        Assert.Equal(0, LineCount.Lines(""));
        Assert.Equal(2, LineCount.Lines("a\nb"));
    }

    [Fact]
    public void Totals_by_kind_day_project_and_session_and_cost_per_hundred_lines_added()
    {
        var d = new DateOnly(2026, 12, 1);
        LineEdit E(string file, int a, int r, string project = "shop", string session = "s1", int day = 0) => new(d.AddDays(day), project, file, a, r, session);
        List<LineEdit> all = [E("a.cs", 10, 2), E("a.cs", 5, 0, day: 1), E("b.md", 4, 1, "notes", "s2"), E("c.json", 1, 1, session: "s2", day: 2)];

        var code = LinesChanged.Of(all, new HashSet<string> { LineCount.Code });
        Assert.Equal(new LineTotal(15, 2, 1), LinesChanged.Sum(code));
        Assert.Equal([LineCount.Code, LineCount.Docs, LineCount.Config, LineCount.Other], LinesChanged.ByKind(all).Select(k => k.Kind));
        Assert.Equal(new LineTotal(4, 1, 1), LinesChanged.ByKind(all)[1].Total);
        Assert.Equal([(d, 10, 2), (d.AddDays(1), 5, 0), (d.AddDays(2), 0, 0)], LinesChanged.ByDay(code, d, d.AddDays(2)));
        Assert.Equal(["shop", "notes"], LinesChanged.ByProject(all).Select(p => p.Project));
        Assert.Equal(["s1", "s2"], LinesChanged.BySession(all).Select(s => s.Session));
        Assert.Equal(2m, LinesChanged.PerHundredAdded(0.30m, 15));
        Assert.Null(LinesChanged.PerHundredAdded(1m, 0));
        Assert.Equal(2, LineCount.Sum([E("a.cs", 1, 0), E("a.cs", 2, 1), E("b.cs", 1, 0)]).Count);
    }
}
