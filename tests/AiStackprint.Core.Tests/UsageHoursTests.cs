// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

using Xunit;

namespace AiStackprint.Core.Tests;

public sealed class UsageHoursTests
{
    private static UsageEvent Ev(DateTime t, long input, long output = 0, long cacheRead = 0, long cacheWrite = 0) =>
        new(t, "m", "p", input, output, cacheRead, cacheWrite, 0, false);

    [Fact]
    public void Replies_are_summed_per_day_and_hour_without_cache_reads()
    {
        var mon = new DateTime(2026, 11, 9, 9, 5, 0, DateTimeKind.Local);   // a Monday
        List<UsageEvent> events = [Ev(mon, 10, 5), Ev(mon.AddMinutes(50), 1, 1, cacheRead: 999, cacheWrite: 3), Ev(mon.AddHours(1), 7), Ev(mon.AddDays(1), 2)];

        var hours = UsageHours.Bucket(events);

        Assert.Equal(3, hours.Count);
        Assert.Contains(new HourUse(new(2026, 11, 9), 9, 20), hours);   // 10 + 5 + 1 + 1 + 3, the cache read apart
        Assert.Contains(new HourUse(new(2026, 11, 9), 10, 7), hours);
        Assert.Contains(new HourUse(new(2026, 11, 10), 9, 2), hours);
    }

    [Fact]
    public void A_weekday_is_averaged_over_the_days_of_that_weekday_in_the_period_so_five_Mondays_are_not_taller_than_four()
    {
        // 2026-11-02 (Mon) .. 2026-11-30 (Mon): five Mondays, four of each other weekday
        DateOnly first = new(2026, 11, 2), last = new(2026, 11, 30);
        List<HourUse> hours = [new(new(2026, 11, 2), 9, 100), new(new(2026, 11, 9), 9, 100), new(new(2026, 11, 3), 14, 80), new(new(2026, 11, 10), 14, 80), new(new(2026, 10, 30), 9, 5000)];

        var w = UsageHours.ByWeekday(hours, first, last);

        Assert.Equal(7, w.Length);
        Assert.All(w, d => Assert.Equal(24, d.Length));
        Assert.Equal(200.0 / 5, w[0][9]);   // Monday: 200 tokens over 5 Mondays
        Assert.Equal(160.0 / 4, w[1][14]);   // Tuesday: over 4
        Assert.Equal(0, w[4][9]);   // the Friday before the period is left out
    }

    [Fact]
    public void Monday_is_first_and_Sunday_last()
    {
        Assert.Equal(0, UsageHours.Weekday(new(2026, 11, 9)));
        Assert.Equal(6, UsageHours.Weekday(new(2026, 11, 15)));
    }
}
