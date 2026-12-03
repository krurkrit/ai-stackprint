// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>A limit reset the provider has granted and nobody has used yet: used once, it empties the limit windows; at <paramref name="ExpiresAt"/> it is lost.</summary>
/// <param name="Title">What the provider calls it ("Full reset (Weekly + 5 hr)").</param>
public record LimitReset(DateTime ExpiresAt, DateTime? GrantedAt, string Title);

/// <summary>
/// The even pace to one reset's expiry: 0 % at <paramref name="From"/> (the start of the weekly window it expires in) to 100 % at the expiry.
/// <paramref name="PerDay"/> is what you must use each day to be at the cap by then (from now when the expiry is in the current window, else from the weekly reset).
/// </summary>
public record ResetLine(LimitReset Reset, DateTime From, double PerDay, bool InThisWindow);

/// <summary>Works out, for each unused limit reset, how fast the weekly limit must be used to reach the cap before the reset expires.</summary>
public static class ResetPlan
{
    /// <summary>The least time a pace is worked out over, so a reset that expires just after a weekly reset does not ask for an unbounded rate.</summary>
    private static readonly TimeSpan _least = TimeSpan.FromHours(1);

    /// <summary>
    /// A line per reset that has not expired, soonest first. Weekly windows are <paramref name="end"/> − <paramref name="start"/> long and follow
    /// one another; a reset belongs to the window its expiry falls in. Assumes using a reset leaves the weekly reset date where it is.
    /// </summary>
    public static List<ResetLine> Compute(IReadOnlyList<LimitReset> resets, DateTime start, DateTime end, double used, DateTime now)
    {
        var week = end - start;
        var lines = new List<ResetLine>();
        if (week <= TimeSpan.Zero)
        {
            return lines;
        }

        foreach (var r in resets.Where(r => r.ExpiresAt > now).OrderBy(r => r.ExpiresAt))
        {
            if (r.ExpiresAt < end)
            {
                var left = Math.Max((r.ExpiresAt - now).TotalDays, _least.TotalDays);
                lines.Add(new(r, start, used >= 100 ? 0 : (100 - used) / left, true));
                continue;
            }

            var from = end + week * Math.Floor((r.ExpiresAt - end) / week);   // the weekly reset before the expiry
            lines.Add(new(r, from, 100 / Math.Max((r.ExpiresAt - from).TotalDays, _least.TotalDays), false));
        }

        return lines;
    }
}
