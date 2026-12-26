// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>When the work happens: tokens by hour of day, for each weekday. Kept per file with the usage buckets, so a log is read once for both.</summary>
public static class UsageHours
{
    /// <summary>Per day, hour and model, from the replies' own times.</summary>
    public static List<HourUse> Bucket(IEnumerable<UsageEvent> events) =>
        [.. events.GroupBy(e => (Day: DateOnly.FromDateTime(e.Time), e.Time.Hour, e.Model))
            .Select(g => new HourUse(g.Key.Day, g.Key.Hour, g.Sum(e => e.Input + e.Output + e.CacheWrite), g.Key.Model))];

    /// <summary>A pause between two replies longer than this counts as this much: the user went away.</summary>
    public static readonly TimeSpan IdleAfter = TimeSpan.FromMinutes(30);

    /// <summary>The events of one file as a session; null with none. The project is the one with the most tokens.</summary>
    public static SessionSpan? Span(IReadOnlyCollection<UsageEvent> events)
    {
        if (events.Count == 0)
        {
            return null;
        }

        var project = events.GroupBy(e => e.Project).OrderByDescending(g => g.Sum(e => e.Input + e.Output + e.CacheWrite)).First().Key;
        var times = events.Select(e => e.Time).Order().ToList();
        var active = times.Zip(times.Skip(1), (a, b) => (b - a) < IdleAfter ? (b - a) : IdleAfter).Aggregate(TimeSpan.Zero, (sum, g) => sum + g);
        return new(project, times[0], times[^1], events.Sum(e => e.Input + e.Output + e.CacheWrite), events.Count, active.TotalMinutes, string.Join('\n', events.Select(e => e.Model).Where(m => m.Length > 0).Distinct().Order(StringComparer.Ordinal)));
    }

    /// <summary>A steady number from 0 up to (not including) 1 for a path, to spread dots sideways: the same session is always in the same place.</summary>
    public static double Jitter(string path)
    {
        uint h = 2166136261;   // FNV-1a
        foreach (var c in path)
        {
            h = (h ^ c) * 16777619;
        }

        return h / 4294967296.0;
    }

    /// <summary>Monday is 0.</summary>
    public static int Weekday(DateOnly day) => ((int)day.DayOfWeek + 6) % 7;

    /// <summary>
    /// For each weekday (Monday first) the 24 hours' tokens on an average day of that weekday in <paramref name="first"/>..<paramref name="last"/>: the sum divided by how many
    /// such days the period has (a day with no use counts), so a weekday that occurs five times is not taller than one that occurs four.
    /// </summary>
    public static double[][] ByWeekday(IEnumerable<HourUse> hours, DateOnly first, DateOnly last)
    {
        var sums = Enumerable.Range(0, 7).Select(_ => new double[24]).ToArray();
        foreach (var h in hours)
        {
            if (h.Day >= first && h.Day <= last && h.Hour is >= 0 and < 24)
            {
                sums[Weekday(h.Day)][h.Hour] += h.Tokens;
            }
        }

        var days = new int[7];
        for (var d = first; d <= last; d = d.AddDays(1))
        {
            days[Weekday(d)]++;
        }

        for (var w = 0; w < 7; w++)
        {
            for (var h = 0; h < 24; h++)
            {
                sums[w][h] = days[w] == 0 ? 0 : sums[w][h] / days[w];
            }
        }

        return sums;
    }
}
