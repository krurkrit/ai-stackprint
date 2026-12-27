// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace AiStackprint.Services;

/// <summary>
/// The usage of past days, kept by the app so the Usage page does not lose a day when the tool deletes its logs (Claude Code removes
/// transcripts older than 30 days). One file per month in <c>usage/YYYY-MM.jsonl</c>, one <c>{t, app, v}</c> per line: <c>b</c> a bucket
/// (day, model, project, price split, token counts), <c>h</c> the tokens of an hour, <c>s</c> a session (without the log file's path),
/// <c>u</c> how often a skill was used on a day (<see cref="ItemUse"/>).
/// Counts only: no prompts, replies or file names. <see cref="Save"/> replaces the rows of a day with the logs' when those hold at least as
/// many replies as the archive (a day half-deleted by the tool keeps the archive's rows); days older than the retention are deleted.
/// Month files are written whole, to a temporary file first. A line that cannot be read is skipped. See <see cref="Merge"/>.
/// </summary>
public sealed partial class UsageArchive(string folder, Func<int>? retentionDays = null, Func<DateTime>? clock = null, Func<bool>? enabled = null)
{
    private static readonly JsonSerializerOptions _json = new(JsonSerializerDefaults.Web) { DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingDefault };
    private readonly Func<DateTime> _clock = clock ?? (() => DateTime.Now);
    private readonly Lock _lock = new();
    private Dictionary<string, ArchiveData>? _apps;

    private sealed record Line<TRow>([property: JsonPropertyName("t")] string Kind, string App, TRow V);

    /// <summary>The archive in <c>~/.ai-stackprint/usage</c>, as the settings say (read each time: a changed setting counts at once).</summary>
    public static UsageArchive Default(Func<Models.Settings> settings) =>
        new(Path.Combine(DataFolder.Root, "usage"), () => settings().UsageArchiveDays, null, () => settings().UsageArchiveEnabled);

    /// <summary>Days kept, 1 to <see cref="MaxDays"/>: a setting outside that (0, negative, larger) is <see cref="MaxDays"/>. Older days are not kept: they are rarely looked at.</summary>
    public int RetentionDays => Days(retentionDays?.Invoke());

    /// <summary>The days a setting means (see <see cref="RetentionDays"/>); the limit readings follow it too.</summary>
    public static int Days(int? setting) => setting is > 0 and <= MaxDays and var n ? n : MaxDays;

    public const int MaxDays = 90;

    /// <summary>The folder the month files are in.</summary>
    public string Folder => folder;

    /// <summary>The files (one per month), for the size and for removing them.</summary>
    public IReadOnlyList<string> Files() => Directory.Exists(folder) ? [.. Directory.GetFiles(folder, "*.jsonl").Order()] : [];

    /// <summary>Their size in bytes.</summary>
    public long Bytes() => Files().Sum(f => new FileInfo(f).Length);

    /// <summary>The first and last day kept for the app, or null when it has none.</summary>
    public (DateOnly First, DateOnly Last)? Span(string appId)
    {
        lock (_lock)
        {
            var days = DaysOf(Apps().GetValueOrDefault(appId));
            return days.Count == 0 ? null : (days.Min(), days.Max());
        }
    }

    /// <summary>The apps that have rows.</summary>
    public IReadOnlyList<string> AppIds()
    {
        lock (_lock)
        {
            return [.. Apps().Where(a => DaysOf(a.Value).Count > 0).Select(a => a.Key).Order(StringComparer.Ordinal)];
        }
    }

    /// <summary>Moves the month files to the Recycle Bin or Trash (<paramref name="trashRoot"/>: a folder instead, for tests) and forgets the rows. Returns the files that could not be moved.</summary>
    public List<string> Clear(string? trashRoot = null)
    {
        lock (_lock)
        {
            var failed = new List<string>();
            foreach (var f in Files())
            {
                try
                {
                    LogTrash.ToTrash(f, trashRoot);
                }
                catch (Exception e) when (e is IOException or UnauthorizedAccessException or PlatformNotSupportedException) { failed.Add(f); }
            }

            _apps = null;   // read again from what is left
            return failed;
        }
    }

    /// <summary>An app's rows from <paramref name="from"/> to <paramref name="to"/> (both included).</summary>
    public ArchiveData Read(string appId, DateOnly from, DateOnly to)
    {
        lock (_lock)
        {
            var d = Apps().GetValueOrDefault(appId) ?? ArchiveData.Empty;
            return new([.. d.Buckets.Where(b => b.Day >= from && b.Day <= to)], [.. d.Hours.Where(h => h.Day >= from && h.Day <= to)],
                [.. d.Spans.Where(s => DateOnly.FromDateTime(s.Start) >= from && DateOnly.FromDateTime(s.Start) <= to)])
            { Uses = [.. d.Uses.Where(u => u.Day >= from && u.Day <= to)] };
        }
    }

    /// <summary>
    /// Keeps the days of <paramref name="read"/> (a usage read of the app's logs) that are inside the retention, and deletes the days past it.
    /// A day already kept is replaced only when the logs hold at least as many replies for it.
    /// </summary>
    public void Save(string appId, UsageResult read, DateTime? now = null)
    {
        lock (_lock)
        {
            var apps = Apps();
            var d = apps.GetValueOrDefault(appId) ?? ArchiveData.Empty;
            var today = DateOnly.FromDateTime(now ?? _clock());
            var changed = new HashSet<DateOnly>();
            foreach (var (day, rows, hours, spans) in Pending(d, read, today))
            {
                d.Buckets.RemoveAll(b => b.Day == day);
                d.Hours.RemoveAll(h => h.Day == day);
                d.Spans.RemoveAll(s => DateOnly.FromDateTime(s.Start) == day);
                d.Buckets.AddRange(rows);
                d.Hours.AddRange(hours);
                d.Spans.AddRange(spans);
                changed.Add(day);
            }

            apps[appId] = d;
            Write(apps, changed.Select(Month).Concat(Drop(apps, today)).ToHashSet());
            if (read.Uses != null)
            {
                SaveUses(appId, read.Uses, now ?? _clock());
            }
        }
    }

    /// <summary>The days of <paramref name="read"/> that <see cref="Save"/> would write: inside the retention, not newer than today, with at least as many replies as kept, and not the same as kept.</summary>
    private List<(DateOnly Day, List<UsageBucket> Rows, List<HourUse> Hours, List<SessionUse> Spans)> Pending(ArchiveData d, UsageResult read, DateOnly today)
    {
        var pending = new List<(DateOnly, List<UsageBucket>, List<HourUse>, List<SessionUse>)>();
        foreach (var day in read.Buckets.Where(b => b.Day <= today && InRetention(b.Day, today)).GroupBy(b => b.Day))
        {
            if (day.Sum(b => b.Messages) < d.Buckets.Where(b => b.Day == day.Key).Sum(b => b.Messages))
            {
                continue;   // the logs lost part of this day: the archive has more
            }

            var hours = (read.Hours ?? []).Where(h => h.Day == day.Key).ToList();
            var spans = (read.Spans ?? []).Where(s => DateOnly.FromDateTime(s.Start) == day.Key).Select(s => s with { Path = "" }).ToList();
            if (d.Buckets.Where(b => b.Day == day.Key).ToHashSet().SetEquals(day) && d.Hours.Where(h => h.Day == day.Key).ToHashSet().SetEquals(hours)
                && d.Spans.Where(s => DateOnly.FromDateTime(s.Start) == day.Key).ToHashSet().SetEquals(spans))
            {
                continue;   // nothing new: the file is not written again
            }

            pending.Add((day.Key, [.. day], hours, spans));
        }

        return pending;
    }

    /// <summary>The days <see cref="Save"/> of <paramref name="read"/> would add or replace (what an import changes).</summary>
    public List<DateOnly> WouldChange(string appId, UsageResult read, DateTime? now = null)
    {
        lock (_lock)
        {
            var d = Apps().GetValueOrDefault(appId) ?? ArchiveData.Empty;
            var today = DateOnly.FromDateTime(now ?? _clock());
            return [.. Pending(d, read, today).Select(p => p.Day).Union(PendingUses(d, read.Uses ?? [], today).Where(p => p.Rows.Exists(u => u.Count > 0)).Select(p => p.Day)).Order()];
        }
    }

    /// <summary>Deletes the days past the retention (the app calls it after a setting change; <see cref="Save"/> does it too).</summary>
    public void Trim(DateTime? now = null)
    {
        lock (_lock)
        {
            var apps = Apps();
            Write(apps, Drop(apps, DateOnly.FromDateTime(now ?? _clock())).ToHashSet());
        }
    }

    private bool InRetention(DateOnly day, DateOnly today) => day > today.AddDays(-RetentionDays);

    /// <summary>Removes the rows past the retention from memory; the months they were in.</summary>
    private List<string> Drop(Dictionary<string, ArchiveData> apps, DateOnly today)
    {
        var months = new List<string>();
        foreach (var d in apps.Values)
        {
            foreach (var day in DaysOf(d).Where(x => !InRetention(x, today)).ToList())
            {
                d.Buckets.RemoveAll(b => b.Day == day);
                d.Hours.RemoveAll(h => h.Day == day);
                d.Spans.RemoveAll(s => DateOnly.FromDateTime(s.Start) == day);
                months.Add(Month(day));
            }

            months.AddRange(d.Uses.Where(u => !InRetention(u.Day, today)).Select(u => Month(u.Day)));
            d.Uses.RemoveAll(u => !InRetention(u.Day, today));
        }

        return months;
    }

    private static HashSet<DateOnly> DaysOf(ArchiveData? d) => d == null ? [] : [.. d.Buckets.Select(b => b.Day), .. d.Hours.Select(h => h.Day), .. d.Spans.Select(s => DateOnly.FromDateTime(s.Start))];

    private static string Month(DateOnly day) => day.ToString("yyyy-MM", CultureInfo.InvariantCulture);

    private Dictionary<string, ArchiveData> Apps()
    {
        if (_apps != null)
        {
            return _apps;
        }

        _apps = [];
        foreach (var file in Files())
        {
            foreach (var (kind, app, v) in ReadLines(file))
            {
                if (!_apps.TryGetValue(app, out var d))
                {
                    _apps[app] = d = ArchiveData.Empty;
                }

                switch (kind)
                {
                    case "b" when v.Deserialize<UsageBucket>(_json) is { } b: d.Buckets.Add(b); break;
                    case "h" when v.Deserialize<HourUse>(_json) is { } h: d.Hours.Add(h); break;
                    case "u" when v.Deserialize<ItemUse>(_json) is { } u: d.Uses.Add(u); break;
                    case "s" when v.Deserialize<SessionUse>(_json) is { } s: d.Spans.Add(s); break;
                }
            }
        }

        return _apps;
    }

    private static IEnumerable<(string Kind, string App, JsonElement V)> ReadLines(string file)
    {
        var lines = new List<(string, string, JsonElement)>();
        try
        {
            foreach (var text in File.ReadLines(file))
            {
                try
                {
                    using var doc = JsonDocument.Parse(text);
                    var r = doc.RootElement;
                    if (r.TryGetProperty("t", out var t) && r.TryGetProperty("app", out var a) && r.TryGetProperty("v", out var v) && t.GetString() is { } k && a.GetString() is { } app)
                    {
                        lines.Add((k, app, v.Clone()));
                    }
                }
                catch (JsonException) { }   // a line cut short or not ours: the others are kept
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }

        return lines;
    }
}
