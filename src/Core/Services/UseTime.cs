// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Globalization;

namespace AiStackprint.Services;

/// <summary>How long hook runs took, from the time the log has for each.</summary>
/// <param name="Ms">All of them added up. Hooks on one event can run side by side, so the user may have waited less.</param>
/// <param name="Runs">The runs with a time in the log: a few have none.</param>
/// <param name="Slowest">The longest one, in milliseconds.</param>
public sealed record UseTime(long Ms, int Runs, long Slowest)
{
    private const double Second = 1000, Minute = 60 * Second;

    public long Average => Ms / Math.Max(1, Runs);

    /// <summary>"280 ms", "1.9 s", "16 s", "13 min", "4 h 24 min".</summary>
    public static Phrase Text(long ms)
    {
        var minutes = (int)Math.Round(ms / Minute);
        return ms switch
        {
            < 1000 => Phrase.Of("time.span.ms", ("number", ms)),
            < 9950 => Phrase.Of("time.span.seconds", ("seconds", (ms / Second).ToString("0.0", CultureInfo.CurrentCulture))),
            < 59500 => Phrase.Of("time.span.seconds", ("seconds", Math.Round(ms / Second))),
            _ when minutes < 60 => Phrase.Of("time.span.minutes", ("minutes", minutes)),
            _ when minutes < 24 * 60 => Phrase.Of("time.span.hours", ("hours", minutes / 60), ("minutes", minutes % 60)),
            _ => Phrase.Of("time.span.days", ("days", minutes / (24 * 60)), ("hours", minutes / 60 % 24))
        };
    }

    /// <summary>Null when none of them has a time.</summary>
    public static UseTime? Sum(IEnumerable<UseTime?> times) =>
        times.OfType<UseTime>().Aggregate((UseTime?)null, (a, b) => a == null ? b : new(a.Ms + b.Ms, a.Runs + b.Runs, Math.Max(a.Slowest, b.Slowest)));
}
