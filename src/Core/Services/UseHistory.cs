// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>How often one thing (a skill, plugin, server, agent, command or hook) was used on each of the last <see cref="ItemUseReader.Days"/> days.</summary>
/// <param name="From">The first day counted; null: the app does not log what it used (never called unused).</param>
/// <param name="Uses">Its uses; empty when there are none.</param>
/// <param name="Estimate">See <see cref="ItemUses.Estimate"/>.</param>
public sealed record UseHistory(DateOnly? From, IReadOnlyList<ItemUse> Uses, bool Estimate)
{
    public static readonly UseHistory Unknown = new(null, [], false);

    /// <summary>An item younger than this is not called unused.</summary>
    public const int NewDays = 30;

    public bool Known => From != null;

    public DateOnly? Last => Uses.Count == 0 ? null : Uses.Max(u => u.Day);

    /// <summary>The uses from <paramref name="from"/> on.</summary>
    public int Count(DateOnly from) => Uses.Where(u => u.Day >= from).Sum(u => u.Count);

    /// <summary>How long the runs from <paramref name="from"/> on took; null when the log has no times.</summary>
    public UseTime? Time(DateOnly from) => UseTime.Sum(Uses.Where(u => u.Day >= from).Select(u => u.Time));

    /// <summary>The uses on each day from <paramref name="from"/> to <paramref name="to"/>.</summary>
    public long[] PerDay(DateOnly from, DateOnly to) => PerDay(from, to, u => u.Count);

    /// <summary>The milliseconds its runs took on each day.</summary>
    public long[] MsPerDay(DateOnly from, DateOnly to) => PerDay(from, to, u => u.Time?.Ms ?? 0);

    private long[] PerDay(DateOnly from, DateOnly to, Func<ItemUse, long> value)
    {
        var days = new long[to.DayNumber - from.DayNumber + 1];
        foreach (var u in Uses.Where(u => u.Day >= from && u.Day <= to))
        {
            days[u.Day.DayNumber - from.DayNumber] += value(u);
        }

        return days;
    }

    /// <summary>Not used on any of the last 90 days, all of them counted, and not installed in the last <see cref="NewDays"/> days: what "Remove unused" offers.</summary>
    public bool Unused(DateOnly today, DateOnly? installed) =>
        From <= today.AddDays(1 - ItemUseReader.Days) && Uses.Count == 0 && installed <= today.AddDays(-NewDays);
}
