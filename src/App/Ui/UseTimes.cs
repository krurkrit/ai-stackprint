// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Ui;

/// <summary>How long hook runs took, as text and as the unit of a chart.</summary>
internal static class UseTimes
{
    private const double Second = 1000, Minute = 60 * Second, Hour = 60 * Minute;

    /// <summary>"280 ms", "1.9 s", "16 s", "13 min", "4 h 24 min".</summary>
    public static string Text(long ms) => ms switch
    {
        < 1000 => T.Get("time.span.ms", ("number", ms)),
        < 9950 => T.Get("time.span.seconds", ("seconds", (ms / Second).ToString("0.0", System.Globalization.CultureInfo.CurrentCulture))),
        < 59500 => T.Get("time.span.seconds", ("seconds", Math.Round(ms / Second))),
        < 3570000 => T.Get("time.span.minutes", ("minutes", Math.Round(ms / Minute))),
        _ => LimitNames.Span(TimeSpan.FromMinutes(Math.Round(ms / Minute)))
    };

    /// <summary>The unit a chart with this largest day counts in: its milliseconds, and its axis text.</summary>
    public static (double Ms, string Text) Unit(long largest) => largest switch
    {
        < 3 * (long)Minute => (Second, T.Get("time.unit.seconds")),
        < 5 * (long)Hour => (Minute, T.Get("time.unit.minutes")),
        _ => (Hour, T.Get("time.unit.hours"))
    };
}
