// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>How long hook runs took, from the time the log has for each.</summary>
/// <param name="Ms">All of them added up. Hooks on one event can run side by side, so the user may have waited less.</param>
/// <param name="Runs">The runs with a time in the log: a few have none.</param>
/// <param name="Slowest">The longest one, in milliseconds.</param>
public sealed record UseTime(long Ms, int Runs, long Slowest)
{
    public long Average => Ms / Math.Max(1, Runs);

    /// <summary>Null when none of them has a time.</summary>
    public static UseTime? Sum(IEnumerable<UseTime?> times) =>
        times.OfType<UseTime>().Aggregate((UseTime?)null, (a, b) => a == null ? b : new(a.Ms + b.Ms, a.Runs + b.Runs, Math.Max(a.Slowest, b.Slowest)));
}
