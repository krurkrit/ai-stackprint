// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using AiStackprint.Services;

using Xunit;

namespace AiStackprint.Core.Tests;

public sealed class ScanAndHealthTests : IDisposable
{
    private readonly string _tmp = Directory.CreateTempSubdirectory("aistack-").FullName;
    public void Dispose() => Directory.Delete(_tmp, true);

    [Fact]
    public void Crash_log_records_and_reports_new_entries_once()
    {
        Assert.False(CrashLog.TakeNew(_tmp));
        CrashLog.Write("The app closed after this error", new InvalidOperationException("boom"), _tmp);
        var text = File.ReadAllText(Path.Combine(_tmp, "crash.log"));
        Assert.Contains("InvalidOperationException: boom", text);
        Assert.True(CrashLog.TakeNew(_tmp));
        Assert.False(CrashLog.TakeNew(_tmp));
    }

    [Fact]
    public void Scan_diff_saves_its_time_in_UTC_and_gives_it_back_in_local_time_also_from_an_older_file_that_held_local_time()
    {
        var file = Path.Combine(_tmp, "last-scan.json");
        var a = new Item("Skill", "a", "", "App", "User", "/s/a/SKILL.md") { App = "app" };
        ScanDiff.Update([a], file);
        Assert.Contains("Z\"", File.ReadAllText(file));   // "2026-11-18T05:00:00.123Z": UTC, no offset to get wrong when the time zone changes

        var older = DateTimeOffset.Now.AddHours(-2);
        File.WriteAllText(file, $$"""{"Time":"{{older:yyyy-MM-ddTHH:mm:ss.fffzzz}}","Items":[]}""");   // what older versions wrote: local time with its offset
        var since = ScanDiff.Update([a], file).Since!.Value;
        Assert.Equal(DateTimeKind.Local, since.Kind);
        Assert.InRange((older.LocalDateTime - since).TotalSeconds, -1, 1);
    }

    [Fact]
    public void Scan_diff_reports_added_removed_and_edited_config()
    {
        var file = Path.Combine(_tmp, "last-scan.json");
        var cfg = Path.Combine(_tmp, "CLAUDE.md");
        File.WriteAllText(cfg, "x");
        var a = new Item("Skill", "a", "", "App", "User", "/s/a/SKILL.md") { App = "app" };
        var c = new Item("Config", "CLAUDE.md", "Instructions", "App", "User", cfg) { App = "app" };
        Assert.Null(ScanDiff.Update([a, c], file).Since);
        File.SetLastWriteTimeUtc(cfg, DateTime.UtcNow.AddMinutes(1));
        var b = a with
        {
            Name = "b",
            Path = "/s/b/SKILL.md"
        };
        var r = ScanDiff.Update([b, c], file);
        Assert.NotNull(r.Since);
        Assert.Equal([("Added", "b"), ("Edited", "CLAUDE.md"), ("Removed", "a")], r.Changes.Select(x => (x.What, x.Name)).OrderBy(x => x.What));
        Assert.Empty(ScanDiff.Update([b, c], file).Changes);

        var state = c with
        {
            Name = ".claude.json",
            AppWritten = true
        };   // the app saves it on its own: edits are not changes
        ScanDiff.Update([state], file);
        File.SetLastWriteTimeUtc(cfg, DateTime.UtcNow.AddMinutes(2));
        Assert.Empty(ScanDiff.Update([state], file).Changes);
    }

    [Fact]
    public void Health_flags_missing_plugins_and_a_large_claude_skill_list()
    {
        var plugin = new Item("Plugin", "gone@market", "", "Claude Code", "User", Path.Combine(_tmp, "nope")) { App = "claude-code" };
        var skills = Enumerable.Range(0, 12).Select(i => new Item("Skill", $"s{i}", new string('d', 900), "Claude Code", "User", Path.Combine(_tmp, $"s{i}", "SKILL.md"))
        {
            App = "claude-code",
            Invokers = ["Agent", "User"]
        }).ToList();
        var issues = Health.Compute([.. skills, plugin]);
        Assert.Contains(issues, h => h.Area == "Plugins" && h.Finding.Warning && h.Finding.Text.English.Contains("folder is missing"));
        Assert.Contains(issues, h => h.Subject == "Claude Code skill list" && h.Finding.Warning);
    }
}
