// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>Tokens (input, output and cache writes, as the Usage page counts them) of one local hour of one day.</summary>
public record HourUse(DateOnly Day, int Hour, long Tokens);

/// <summary>When the work happens: tokens by hour of day, for each weekday. Kept per file with the usage buckets, so a log is read once for both.</summary>
public static class UsageHours
{
    /// <summary>Per day and hour, from the replies' own times.</summary>
    public static List<HourUse> Bucket(IEnumerable<UsageEvent> events) =>
        [.. events.GroupBy(e => (Day: DateOnly.FromDateTime(e.Time), e.Time.Hour))
            .Select(g => new HourUse(g.Key.Day, g.Key.Hour, g.Sum(e => e.Input + e.Output + e.CacheWrite)))];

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
