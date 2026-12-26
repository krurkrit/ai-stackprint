// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Text.Json;

using AiStackprint.Models;
using AiStackprint.Services;
using Xunit;

namespace AiStackprint.Core.Tests;

/// <summary>The Health row about how long Claude Code keeps its session files, and Set to 90 days.</summary>
public sealed class CleanupPeriodTests : IDisposable
{
    private readonly string _home = Path.Combine(Path.GetTempPath(), "sp-cleanup-" + Guid.NewGuid().ToString("N"));
    private readonly AppDefinition _claude;

    public CleanupPeriodTests()
    {
        Directory.CreateDirectory(_home);
        _claude = new()
        {
            Id = "claude-code",
            Name = "Claude Code",
            Configs =
            [
                new() { Path = "~/.claude/settings.json", Level = "User", Kind = "settings" },
                new() { Path = Path.Combine(_home, "managed", "managed-settings.json"), Level = "System", Kind = "settings", Label = "Managed" }   // the real one is in Program Files or /etc
            ],
            Logs = [new() { Path = "~/.claude/projects", Label = "Sessions", Pattern = "*.jsonl", Depth = 3, Format = "claude-session" }]
        };
    }

    public void Dispose() => Directory.Delete(_home, true);

    private string User => Path.Combine(_home, ".claude", "settings.json");
    private string Managed => Path.Combine(_home, "managed", "managed-settings.json");

    private static void Write(string path, string text)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, text);
    }

    private HealthIssue? Row(bool found = true, int archive = 90, IEnumerable<Item>? items = null) =>
        CleanupPeriod.ForHealth([_claude], items ?? [], _home, found, archive);

    [Fact]
    public void Not_set_is_a_guideline_with_a_fix_on_the_user_s_settings_file()
    {
        Write(User, "{ \"model\": \"opus\" }");
        var item = new Item("Config", "settings.json", "Settings", "", "User", User) { App = "claude-code" };
        var row = Row(items: [item])!;
        Assert.Equal("Config files", row.Area);
        Assert.Equal("settings.json", row.Subject);
        Assert.False(row.Finding.Warning);
        Assert.Equal(CleanupPeriod.Fix, row.Fix);
        Assert.Same(item, row.Item);   // a click opens Claude Code's page, like the other config rows
        Assert.Equal("Claude Code deletes its session files after 30 days (cleanupPeriodDays is not set). Usage keeps only the counts of older days.", row.Finding.Text.English);
        Assert.EndsWith("Usage has nothing older (the usage archive is off).", Row(archive: 0)!.Finding.Text.English, StringComparison.Ordinal);
        Assert.EndsWith("Usage has nothing older (the usage archive keeps 30 days).", Row(archive: 30)!.Finding.Text.English, StringComparison.Ordinal);   // it keeps no day the logs do not have
        Assert.EndsWith("Usage keeps only the counts of older days.", Row(archive: 60)!.Finding.Text.English, StringComparison.Ordinal);
    }

    [Fact]
    public void No_settings_file_yet_is_the_same_as_not_set()
    {
        var row = Row()!;
        Assert.Contains("after 30 days (cleanupPeriodDays is not set)", row.Finding.Text.English, StringComparison.Ordinal);
        Assert.Equal(CleanupPeriod.Fix, row.Fix);
        Assert.Null(row.Item);
    }

    [Theory]
    [InlineData("{\"cleanupPeriodDays\": 14}", "after 14 days (cleanupPeriodDays: 14)")]
    [InlineData("{\"cleanupPeriodDays\": 1}", "after 1 day (cleanupPeriodDays: 1)")]
    [InlineData("{\"cleanupPeriodDays\": 89}", "after 89 days (cleanupPeriodDays: 89)")]
    public void A_value_under_90_is_named(string json, string said)
    {
        Write(User, json);
        Assert.Contains(said, Row()!.Finding.Text.English, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("{\"cleanupPeriodDays\": 90}")]
    [InlineData("{\"cleanupPeriodDays\": 3650}")]
    [InlineData("{\"cleanupPeriodDays\": 0}")]       // Claude Code rejects it, and what it does then is not documented
    [InlineData("{\"cleanupPeriodDays\": 45.5}")]
    [InlineData("{\"cleanupPeriodDays\": \"30\"}")]
    [InlineData("{ not json")]                        // ConfigChecks reports that one
    [InlineData("[]")]
    public void No_row_at_90_or_more_or_for_a_value_it_cannot_be_sure_of(string json)
    {
        Write(User, json);
        Assert.Null(Row());
    }

    [Fact]
    public void No_row_when_the_scan_did_not_find_Claude_Code()
    {
        Assert.Null(Row(found: false));
        Assert.Null(CleanupPeriod.ForHealth([], [], _home, true, 90));
    }

    [Fact]
    public void A_value_in_the_managed_settings_wins_and_has_no_fix()
    {
        Write(User, "{\"cleanupPeriodDays\": 365}");
        Write(Managed, "{\"cleanupPeriodDays\": 30}");
        var row = Row()!;
        Assert.Null(row.Fix);
        Assert.Equal("managed-settings.json", row.Subject);
        Assert.StartsWith("Your organization's managed settings make Claude Code delete its session files after 30 days", row.Finding.Text.English, StringComparison.Ordinal);
        Assert.Null(CleanupPeriod.Prepare([_claude], _home));   // nothing to set in your own file

        Write(Managed, "{\"cleanupPeriodDays\": 120}");
        Write(User, "{\"cleanupPeriodDays\": 14}");
        Assert.Null(Row());
    }

    [Fact]
    public void Prepare_reads_the_file_again_and_measures_the_session_logs()
    {
        Write(User, "{\"cleanupPeriodDays\": 14}");
        Write(Path.Combine(_home, ".claude", "projects", "p1", "a.jsonl"), new string('x', 1000));
        Write(Path.Combine(_home, ".claude", "projects", "p2", "sub", "b.jsonl"), new string('y', 500));
        var c = CleanupPeriod.Prepare([_claude], _home)!;
        Assert.Equal(User, c.Path);
        Assert.Equal(14, c.From);
        Assert.Equal(14, c.Days);
        Assert.Equal(1500, c.SessionBytes);
        Assert.NotNull(c.Text);

        File.Delete(User);
        var create = CleanupPeriod.Prepare([_claude], _home)!;
        Assert.Null(create.Text);
        Assert.Equal(30, create.Days);

        Write(User, "{\"cleanupPeriodDays\": 90}");
        Assert.Null(CleanupPeriod.Prepare([_claude], _home));   // set elsewhere meanwhile: nothing to change
    }

    [Fact]
    public void Apply_sets_90_keeping_the_file_and_backs_it_up_first()
    {
        const string before = "{\n  // mine\n  \"model\": \"opus\",\n  \"cleanupPeriodDays\": 14\n}\n";
        Write(User, before);
        var backup = CleanupPeriod.Apply(CleanupPeriod.Prepare([_claude], _home)!);
        Assert.Equal("{\n  // mine\n  \"model\": \"opus\",\n  \"cleanupPeriodDays\": 90\n}\n", File.ReadAllText(User));
        Assert.Equal(before, File.ReadAllText(backup!));
        Assert.Null(Row());
    }

    [Fact]
    public void Apply_creates_the_file_with_only_the_key()
    {
        Assert.Null(CleanupPeriod.Apply(CleanupPeriod.Prepare([_claude], _home)!));
        using var doc = JsonDocument.Parse(File.ReadAllText(User));
        Assert.Equal(90, doc.RootElement.GetProperty("cleanupPeriodDays").GetInt32());
        Assert.Single(doc.RootElement.EnumerateObject());
    }

    [Fact]
    public void Apply_is_refused_when_the_file_changed_after_it_was_read()
    {
        Write(User, "{\"model\": \"opus\"}");
        var c = CleanupPeriod.Prepare([_claude], _home)!;
        Write(User, "{\"model\": \"sonnet\", \"theme\": \"dark\"}");
        Assert.Throws<FileChangedException>(() => CleanupPeriod.Apply(c));
        Assert.Equal("{\"model\": \"sonnet\", \"theme\": \"dark\"}", File.ReadAllText(User));

        File.Delete(User);
        var create = CleanupPeriod.Prepare([_claude], _home)!;
        Write(User, "{}");
        Assert.Throws<SaidException>(() => CleanupPeriod.Apply(create));   // made meanwhile: never overwritten
        Assert.Equal("{}", File.ReadAllText(User));
    }
}
