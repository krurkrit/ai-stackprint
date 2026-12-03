// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;
using Xunit;

namespace AiStackprint.Core.Tests;

/// <summary>The archive keeps each day's counts after the tool deletes its logs, replaces a day only with at least as much, and deletes past the retention.</summary>
public sealed class UsageArchiveTests : IDisposable
{
    private static readonly DateTime _now = new(2026, 12, 3, 10, 0, 0, DateTimeKind.Local);
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "sp-archive-" + Guid.NewGuid().ToString("N"));
    private int _days = 90;

    private bool _on = true;

    private UsageArchive Make() => new(_dir, () => _days, () => _now, () => _on);

    public void Dispose()
    {
        if (Directory.Exists(_dir))
        {
            Directory.Delete(_dir, true);
        }
    }

    private static DateOnly Day(string day) => DateOnly.ParseExact(day, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);

    private static UsageBucket Bucket(string day, int messages, long output = 100, string model = "claude-opus-4-5", string project = "app") =>
        new(Day(day), model, project, 10, output, 1000, 50, 0, messages, 0);

    private static UsageResult Result(IEnumerable<UsageBucket> buckets, IEnumerable<HourUse>? hours = null, IEnumerable<SessionUse>? spans = null) =>
        new([.. buckets], 1, 1, false, null, [.. hours ?? []], [.. spans ?? []]);

    [Fact]
    public void Saved_days_come_back_after_a_new_start_with_hours_and_sessions_but_without_the_log_path()
    {
        var span = new SessionUse(@"C:\Users\me\.claude\projects\x\a.jsonl", "app", new(2026, 12, 1, 9, 0, 0, DateTimeKind.Local), new(2026, 12, 1, 10, 0, 0, DateTimeKind.Local), 500, 4, 55);
        Make().Save("claude", Result([Bucket("2026-12-01", 4)], [new(Day("2026-12-01"), 9, 500)], [span]));

        var back = Make().Read("claude", new(2026, 11, 1), new(2026, 12, 31));   // a new object: read from the files
        Assert.Single(back.Buckets);
        Assert.Equal(4, back.Buckets[0].Messages);
        Assert.Equal(500, Assert.Single(back.Hours).Tokens);
        Assert.Equal("", Assert.Single(back.Spans).Path);
        Assert.Equal("app", back.Spans[0].Project);
        Assert.DoesNotContain(@"C:\Users", File.ReadAllText(Assert.Single(Make().Files())));
    }

    [Fact]
    public void Saving_a_day_again_replaces_it_and_never_counts_it_twice()
    {
        var a = Make();
        a.Save("claude", Result([Bucket("2026-12-03", 3, 100)]));
        a.Save("claude", Result([Bucket("2026-12-03", 5, 250)]));

        var rows = Make().Read("claude", new(2026, 12, 3), new(2026, 12, 3)).Buckets;
        Assert.Equal(250, Assert.Single(rows).Output);
    }

    [Fact]
    public void A_day_the_tool_deleted_part_of_keeps_the_archived_rows()
    {
        var a = Make();
        a.Save("claude", Result([Bucket("2026-11-10", 40, 4000)]));
        a.Save("claude", Result([Bucket("2026-11-10", 6, 600)]));   // the tool deleted the older files of that day

        Assert.Equal(40, Assert.Single(a.Read("claude", new(2026, 11, 10), new(2026, 11, 10)).Buckets).Messages);
    }

    [Fact]
    public void Apps_are_kept_apart_and_their_months_go_in_their_own_files()
    {
        var a = Make();
        a.Save("claude", Result([Bucket("2026-11-30", 2), Bucket("2026-12-01", 3)]));
        a.Save("codex", Result([Bucket("2026-12-01", 7, 1, "gpt-5")]));

        Assert.Equal(["2026-11.jsonl", "2026-12.jsonl"], a.Files().Select(Path.GetFileName));
        Assert.Equal(2, a.Read("claude", new(2026, 11, 1), new(2026, 12, 31)).Buckets.Count);
        Assert.Equal("gpt-5", Assert.Single(Make().Read("codex", new(2026, 11, 1), new(2026, 12, 31)).Buckets).Model);
        Assert.Equal((new DateOnly(2026, 11, 30), new DateOnly(2026, 12, 1)), a.Span("claude"));
        Assert.Null(a.Span("cursor"));
    }

    [Fact]
    public void Days_past_the_retention_are_not_kept_and_old_ones_are_deleted_with_their_month()
    {
        var a = Make();
        a.Save("claude", Result([Bucket("2026-09-01", 2), Bucket("2026-12-02", 2)]));   // 3 Dec - 90 days = 4 Sep: the first is too old
        Assert.Equal([new DateOnly(2026, 12, 2)], a.Read("claude", new(2026, 1, 1), new(2026, 12, 31)).Buckets.Select(b => b.Day));
        Assert.Single(a.Files());

        _days = 30;
        a.Save("claude", Result([Bucket("2026-12-03", 1)]), new DateTime(2027, 1, 20, 0, 0, 0, DateTimeKind.Local));   // 20 Jan: everything before 21 Dec goes
        Assert.Empty(a.Read("claude", new(2026, 1, 1), new(2026, 12, 31)).Buckets);
        Assert.Empty(a.Files());
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    [InlineData(365)]
    public void A_setting_outside_one_to_ninety_days_is_ninety(int setting)
    {
        _days = setting;
        var a = Make();
        Assert.Equal(90, a.RetentionDays);
        a.Save("claude", Result([Bucket("2026-09-01", 2), Bucket("2026-09-10", 2)]));   // 3 Dec - 90 days = 4 Sep
        Assert.Equal([new DateOnly(2026, 9, 10)], Make().Read("claude", new(2026, 1, 1), new(2026, 12, 31)).Buckets.Select(b => b.Day));
    }

    [Fact]
    public void A_shorter_retention_is_used_as_set()
    {
        _days = 7;
        Assert.Equal(7, Make().RetentionDays);
    }

    [Fact]
    public void A_broken_line_is_skipped_and_the_rest_is_kept()
    {
        Make().Save("claude", Result([Bucket("2026-12-01", 2), Bucket("2026-12-02", 3)]));
        var file = Make().Files()[0];
        File.AppendAllText(file, "{\"t\":\"b\",\"app\":\"claude\",\"v\":{\"day\":\n{not json}\n");

        Assert.Equal(2, Make().Read("claude", new(2026, 12, 1), new(2026, 12, 31)).Buckets.Count);
    }

    [Fact]
    public void Size_counts_the_files_and_stays_small()
    {
        var a = Make();
        Assert.Equal(0, a.Bytes());
        a.Save("claude", Result(Enumerable.Range(1, 29).Select(i => Bucket("2026-12-01", 3, i, "claude-opus-4-5", "project-" + i))));
        Assert.InRange(a.Bytes(), 1, 29 * 400);
    }

    [Fact]
    public void Merge_uses_the_archive_only_for_days_the_logs_lost_and_counts_nothing_twice()
    {
        var logs = Result([Bucket("2026-12-02", 5, 500), Bucket("2026-12-03", 2, 200)], [new(Day("2026-12-02"), 8, 500)]);
        var archive = new ArchiveData([Bucket("2026-11-01", 9, 900), Bucket("2026-12-02", 5, 111), Bucket("2026-12-03", 6, 600)],
            [new(Day("2026-11-01"), 7, 900), new(Day("2026-12-02"), 8, 111)], []);

        var merged = UsageArchive.Merge(logs, archive);
        var archived = merged.Archived!;

        Assert.Equal([new DateOnly(2026, 11, 1), new DateOnly(2026, 12, 3)], archived.Order());
        Assert.Equal([900L, 500L, 600L], merged.Buckets.Select(b => b.Output));   // 2 Dec: a tie, the logs win; 3 Dec: the archive has more
        Assert.Equal([900L, 500L], merged.Hours!.Select(h => h.Tokens).Order().Reverse());
    }

    [Fact]
    public void Merge_without_an_archive_returns_the_logs_unchanged()
    {
        var logs = Result([Bucket("2026-12-03", 2)]);
        var merged = UsageArchive.Merge(logs, ArchiveData.Empty);
        Assert.Same(logs, merged);
        Assert.Null(merged.Archived);
    }

    [Fact]
    public void Apply_keeps_the_days_read_and_adds_the_ones_the_logs_lost()
    {
        var a = Make();
        a.Apply("claude", Result([Bucket("2026-11-01", 9, 900), Bucket("2026-12-02", 5)]), DateTime.MinValue);   // all of it in the logs now

        var later = a.Apply("claude", Result([Bucket("2026-12-02", 5)]), new DateTime(2026, 11, 1, 0, 0, 0, DateTimeKind.Local));   // 1 Nov deleted by the tool

        Assert.Equal([new DateOnly(2026, 11, 1), new DateOnly(2026, 12, 2)], later.Buckets.Select(b => b.Day));
        Assert.Equal([new DateOnly(2026, 11, 1)], later.Archived!.ToArray());
        var week = a.Apply("claude", Result([Bucket("2026-12-02", 5)]), new DateTime(2026, 11, 27, 0, 0, 0, DateTimeKind.Local));   // a shorter period asks for fewer days
        Assert.Single(week.Buckets);
    }

    [Fact]
    public void Apply_with_the_archive_off_saves_nothing_but_still_shows_what_was_saved()
    {
        Make().Apply("claude", Result([Bucket("2026-11-01", 9)]), DateTime.MinValue);
        _on = false;
        var a = Make();
        var shown = a.Apply("claude", Result([Bucket("2026-12-02", 5)]), DateTime.MinValue);

        Assert.Equal(2, shown.Buckets.Count);
        Assert.Equal([new DateOnly(2026, 11, 1)], a.Read("claude", new(2026, 1, 1), new(2026, 12, 31)).Buckets.Select(b => b.Day));   // 2 Dec was not written
    }

    [Fact]
    public void A_read_that_changed_nothing_does_not_write_the_file_again()
    {
        var a = Make();
        var result = Result([Bucket("2026-12-02", 5)], [new(Day("2026-12-02"), 9, 100)]);
        a.Save("claude", result);
        var file = Assert.Single(a.Files());
        var old = new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        File.SetLastWriteTimeUtc(file, old);

        Make().Save("claude", result);

        Assert.Equal(old, File.GetLastWriteTimeUtc(file));
    }

    [Fact]
    public void Clear_moves_the_files_away_and_forgets_the_rows()
    {
        var a = Make();
        a.Save("claude", Result([Bucket("2026-11-30", 2), Bucket("2026-12-01", 3)]));
        a.Save("codex", Result([Bucket("2026-12-01", 7)]));
        Assert.Equal(["claude", "codex"], a.AppIds());
        var bin = Path.Combine(_dir, "bin");

        Assert.Empty(a.Clear(bin));

        Assert.Empty(a.Files());
        Assert.Empty(a.AppIds());
        Assert.Equal(0, a.Bytes());
        Assert.Equal(2, Directory.GetFiles(Path.Combine(bin, "files")).Length);   // moved, not deleted
        a.Save("claude", Result([Bucket("2026-12-02", 1)]));   // and it keeps working
        Assert.Single(a.Files());
    }
}
