// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;

namespace AiStackprint.Services;

/// <summary>Usage per app from session logs. Buckets per file are cached by path + size + time, so re-opening is instant and the cache stays small.</summary>
public static partial class UsageStats
{
    /// <summary>One file read once: its buckets per day, and its events of the last 8 days (for <see cref="Live(IReadOnlyList{LogFile}, DateTime, CancellationToken)"/>).</summary>
    internal sealed record Parsed(List<UsageBucket> Buckets, List<UsageEvent> Recent, List<HourUse>? Hours = null, SessionSpan? Span = null, List<LineEdit>? Edits = null, List<string>? Efforts = null);

    private static readonly FileMemo<Parsed> _parsed = new("usage-files");

    /// <summary>The file's usage, read only when it is new or changed; <see cref="Compute(IReadOnlyList{LogFile}, DateTime, CancellationToken)"/> and <see cref="Live(IReadOnlyList{LogFile}, DateTime, CancellationToken)"/> share it, so a page reads each log once.</summary>
    private static Parsed Read(LogFile f, ILogParser parser)
    {
        var table = ModelCatalog.Load();   // its tier thresholds split the buckets: changed thresholds read the logs again
        return _parsed.GetOrAdd(f, table.TierKey + "|sessions1|edits1|effort1|models1|" + LogSummary.Build + "|" + f.Format, () =>   // edits1, models1: files read before Lines changed, or before hours and sessions named their models, are read again
        {
            var recent = DateTime.Now.AddDays(-8);
            var events = parser.UsageFile(f.Path).ToList();
            var edits = parser.WholeFile ? [] : LineCount.Sum(parser.Edits(LogReader.Utf8Lines(f.Path, LogSummary.SessionBytes)));
            return new(Bucket(events, table), [.. events.Where(e => e.Time >= recent)], UsageHours.Bucket(events), UsageHours.Span(events), edits, Effort.Steps(events));
        });
    }

    /// <summary>The lines the agent changed in one session log (the usage read's memo, so a log already read is not read again); empty for a format whose logs show no edits.</summary>
    public static List<LineEdit> EditsOf(LogFile f) =>
        LogParsers.Find(f.Format) is { WholeFile: false } parser ? [.. Read(f, parser).Edits ?? []] : [];

    /// <summary>The effort levels of one session log in the order used (<see cref="Effort.Steps"/>); empty when the log has none.</summary>
    public static List<string> EffortsOf(LogFile f) => ReadOne(f)?.Efforts ?? [];

    /// <summary>One file's usage through the shared memo, or null (no parser, vanished or locked). The caller ends with <see cref="Flush"/>, once for all its files.</summary>
    internal static Parsed? ReadOne(LogFile f)
    {
        try
        {
            return LogParsers.Find(f.Format) is { } parser ? Read(f, parser) : null;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    /// <summary>Writes what <see cref="ReadOne"/> added to the memo.</summary>
    internal static void Flush() => _parsed.Flush();

    /// <summary>The app has a log or database whose usage can be read.</summary>
    public static bool Supports(AppDefinition d) => d.Logs.Concat(d.Usage).Any(l => LogParsers.Find(l.Format) != null);

    /// <param name="since">Only usage from this day on; DateTime.MinValue = all.</param>
    public static UsageResult Compute(IReadOnlyList<LogFile> files, DateTime since, CancellationToken ct)
    {
        var first = DateOnly.FromDateTime(since);
        var all = new List<UsageBucket>();
        var hours = new List<HourUse>();
        var spans = new List<SessionUse>();
        var edits = new List<LineEdit>();
        int sessions = 0, withParser = 0;
        var capped = false;
        foreach (var f in files)
        {
            ct.ThrowIfCancellationRequested();
            if (LogParsers.Find(f.Format) is not { } parser)
            {
                continue;
            }

            withParser++;
            if (f.Modified < since)
            {
                continue;   // nothing written since then
            }

            try
            {
                var read = Read(f, parser);
                var buckets = read.Buckets;
                if (!parser.WholeFile && f.Size > LogSummary.SessionBytes)
                {
                    capped = true;
                }

                var inRange = buckets.Where(b => b.Day >= first).ToList();
                if (inRange.Count > 0)
                {
                    sessions++;
                    all.AddRange(inRange);
                    hours.AddRange((read.Hours ?? []).Where(h => h.Day >= first));
                    edits.AddRange((read.Edits ?? []).Where(e => e.Day >= first).Select(e => e with { Session = f.Path }));
                    if (!parser.WholeFile && read.Span is { } span)   // a database holds many sessions: not one
                    {
                        spans.Add(new(f.Path, span.Project, span.Start, span.End, span.Tokens, span.Messages, span.Active, span.Models));
                    }
                }
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }   // vanished or locked
        }
        _parsed.Flush();
        return new(all, sessions, withParser, capped, null, hours, spans, Edits: edits);
    }

    public static UsageResult Compute(IReadOnlyList<LogFile> files, DateTime since) => Compute(files, since, default);

    /// <summary>Use in the last 5 hours and 7 days (exact, from event times), the current 5-hour block, and the latest limit readings.</summary>
    public static UsageLive Live(IReadOnlyList<LogFile> files, DateTime now, CancellationToken ct)
    {
        var withParser = files.Where(f => LogParsers.Find(f.Format) != null).ToList();
        var events = new List<UsageEvent>();
        var limits = new List<LimitSample>();
        foreach (var f in withParser.Where(f => f.Modified >= now.AddDays(-8)))
        {
            ct.ThrowIfCancellationRequested();
            try
            {
                events.AddRange(Read(f, LogParsers.Find(f.Format)!).Recent.Where(e => e.Time >= now.AddDays(-7)));
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
        }
        foreach (var f in withParser.Where(f => !LogParsers.Find(f.Format)!.WholeFile).OrderByDescending(f => f.Modified).Take(3))
        {
            ct.ThrowIfCancellationRequested();
            try { limits.AddRange(LogParsers.Find(f.Format)!.Limits(LogReader.Utf8Lines(f.Path, 2 << 20))); }   // readings are near the end of a file
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
        }
        _parsed.Flush();
        events.Sort((a, b) => a.Time.CompareTo(b.Time));

        DateTime? blockStart = null;
        var last = DateTime.MinValue;
        foreach (var e in events)
        {
            if (blockStart == null || e.Time >= blockStart.Value.AddHours(5) || e.Time - last > TimeSpan.FromHours(5))
            {
                blockStart = new DateTime(e.Time.Year, e.Time.Month, e.Time.Day, e.Time.Hour, 0, 0, e.Time.Kind);
            }

            last = e.Time;
        }
        WindowUse? block = null;
        if (blockStart is { } bs && now < bs.AddHours(5))
        {
            block = Sum(events.Where(e => e.Time >= bs));
        }
        else
        {
            blockStart = null;
        }

        return new([.. limits.GroupBy(l => l.Name).Select(g => g.MaxBy(l => l.Time)!).OrderBy(l => l.WindowMinutes)],
            Sum(events.Where(e => e.Time >= now.AddHours(-5))), Sum(events), blockStart, block);
    }

    public static UsageLive Live(IReadOnlyList<LogFile> files, DateTime now) => Live(files, now, default);

    /// <summary>
    /// The model the app used last: the last <c>"model"</c> value in the end of its newest log, else (no such value there) the model with the most
    /// replies on the last day of that log. Null when no log names one. Reads only the end of a file first: the newest log is often large and in use.
    /// </summary>
    public static string? LastModel(IReadOnlyList<LogFile> files, CancellationToken ct)
    {
        foreach (var f in files.Where(f => LogParsers.Find(f.Format) != null).OrderByDescending(f => f.Modified).Take(5))
        {
            ct.ThrowIfCancellationRequested();
            try
            {
                if (TailModel(f.Path) is { } model)
                {
                    return model;
                }

                var buckets = Read(f, LogParsers.Find(f.Format)!).Buckets;
                if (buckets.Count > 0)
                {
                    var day = buckets.Max(b => b.Day);
                    return buckets.Where(b => b.Day == day).GroupBy(b => b.Model).MaxBy(g => g.Sum(b => b.Messages))!.Key;
                }
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
        }
        return null;
    }

    public static string? LastModel(IReadOnlyList<LogFile> files) => LastModel(files, default);

    private const int TailBytes = 256 * 1024;

    /// <summary>A JSON <c>"model": "…"</c> property (not one escaped inside a string; not a placeholder such as <c>&lt;synthetic&gt;</c>).</summary>
    [System.Text.RegularExpressions.GeneratedRegex("""(?<!\\)"model"\s*:\s*"([^"\\<\s][^"\\]*)"(?!\s*:)""", System.Text.RegularExpressions.RegexOptions.RightToLeft)]
    private static partial System.Text.RegularExpressions.Regex ModelProperty();

    private static string? TailModel(string path)
    {
        using var s = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        var length = Math.Min(s.Length, TailBytes);
        s.Seek(-length, SeekOrigin.End);
        var buffer = new byte[length];
        s.ReadExactly(buffer);
        var m = ModelProperty().Match(System.Text.Encoding.UTF8.GetString(buffer));
        return m.Success ? m.Groups[1].Value : null;
    }

    public static WindowUse Sum(IEnumerable<UsageEvent> events)
    {
        long tokens = 0, reads = 0;
        var n = 0;
        decimal cost = 0;
        var priced = false;
        foreach (var e in events)
        {
            tokens += e.Input + e.Output + e.CacheWrite;
            reads += e.CacheRead;
            n++;
            if (ModelCatalog.Cost(e) is { } c)
            {
                cost += c;
                priced = true;
            }
        }
        return new(tokens, reads, n, priced ? cost : null);
    }

    /// <summary>Per day, model and project, split by price tier (from <paramref name="table"/>'s thresholds), fast mode, US-only processing and effort level.</summary>
    public static List<UsageBucket> Bucket(IEnumerable<UsageEvent> events, ModelTable? table) =>
        [.. events.GroupBy(e => (Day: DateOnly.FromDateTime(e.Time), e.Model, e.Project, Tier: ModelCatalog.TierOf(e.Model, e.RequestInput, table), e.Fast, e.UsOnly, e.Effort))
            .Select(g => new UsageBucket(g.Key.Day, g.Key.Model, g.Key.Project, g.Sum(e => e.Input), g.Sum(e => e.Output), g.Sum(e => e.CacheRead), g.Sum(e => e.CacheWrite),
                g.Sum(e => e.Reasoning), g.Count(), g.Count(e => e.SubAgent), g.All(e => e.Cost != null) ? g.Sum(e => e.Cost!.Value) : null,
                g.Sum(e => e.CacheWrite1h), g.Key.Tier, g.Key.Fast, g.Key.UsOnly, g.Sum(e => e.WebSearches), g.Key.Effort))];

    public static List<UsageBucket> Bucket(IEnumerable<UsageEvent> events) => Bucket(events, null);
}
