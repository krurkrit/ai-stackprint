// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>The last seven days (today and the six before) beside the seven before them, over all apps.</summary>
/// <param name="Before">Null when there is nothing to compare with: the logs do not go back that far, or nothing was used then.</param>
public sealed record WeekReport(DateOnly Today, WeekUse Now, WeekUse? Before)
{
    public const int Days = 7;

    /// <summary>How many days to read: the two weeks, and enough before them to know that the logs go back that far.</summary>
    public const int ReadDays = 30;

    /// <summary>The first of the last seven days.</summary>
    public static DateOnly First(DateOnly today) => today.AddDays(1 - Days);

    /// <param name="read">The use of the last <see cref="ReadDays"/> days.</param>
    public static WeekReport Of(IReadOnlyList<AppUsage> read, DateOnly today)
    {
        var first = First(today);
        var before = Week(read, first.AddDays(-Days));
        var whole = read.Any(a => a.Result.Buckets.Exists(b => b.Day <= first.AddDays(-Days)));
        return new(today, Week(read, first), whole && before.Tokens > 0 ? before : null);
    }

    private static WeekUse Week(IReadOnlyList<AppUsage> read, DateOnly from)
    {
        var to = from.AddDays(Days - 1);
        var perDay = new long[Days];
        var used = new List<UsageBucket>();
        var sessions = 0;
        foreach (var app in read)
        {
            var buckets = app.Result.Buckets.Where(b => b.Day >= from && b.Day <= to).ToList();
            if (buckets.Count == 0)
            {
                continue;
            }

            used.AddRange(buckets);
            // An app that keeps its sessions in one database has no list of them: it counts as one, as on the Usage page
            sessions += Math.Max(1, (app.Result.Spans ?? []).Count(s => DateOnly.FromDateTime(s.Start) <= to && DateOnly.FromDateTime(s.End) >= from));
        }

        foreach (var b in used)
        {
            perDay[b.Day.DayNumber - from.DayNumber] += Tokens(b);
        }

        var projects = used.Where(b => b.Project is not ("" or LogParsers.NoProject)).GroupBy(b => b.Project, StringComparer.OrdinalIgnoreCase)
            .Select(g => (g.Key, Tokens: g.Sum(Tokens))).OrderByDescending(p => p.Tokens).ThenBy(p => p.Key, StringComparer.OrdinalIgnoreCase);

        return new(perDay.Sum(), sessions, used.Select(b => b.Day).Distinct().Count(), perDay, [.. projects]);
    }

    private static long Tokens(UsageBucket b) => b.Input + b.Output + b.CacheWrite;
}
