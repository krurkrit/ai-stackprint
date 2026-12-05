// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Globalization;

namespace AiStackprint.Models;

/// <summary>
/// When alerts may be sent: any time ("always"), only between <see cref="From"/> and <see cref="To"/> ("only"), or not between them ("not"), local time;
/// the period may run past midnight. <see cref="Days"/> (0 = Sunday … 6 = Saturday; empty = every day) are the days a period starts.
/// </summary>
public sealed class AlertHours
{
    public string Mode { get; set; } = "always";
    public string From { get; set; } = "22:00";
    public string To { get; set; } = "08:00";
    public List<int> Days { get; set; } = [];

    /// <summary>Alerts are muted at <paramref name="now"/> (local time): outside "only" hours, inside "not" hours. Times that cannot be read mute nothing.</summary>
    public bool Muted(DateTime now) => Mode switch
    {
        "only" => Parsed() is { } p && !Inside(now, p.From, p.To),
        "not" => Parsed() is { } p && Inside(now, p.From, p.To),
        _ => false
    };

    private (TimeSpan From, TimeSpan To)? Parsed() =>
        TimeSpan.TryParseExact(From, @"hh\:mm", CultureInfo.InvariantCulture, out var f) && TimeSpan.TryParseExact(To, @"hh\:mm", CultureInfo.InvariantCulture, out var t) && f != t
            ? (f, t) : null;

    private bool Inside(DateTime now, TimeSpan from, TimeSpan to)
    {
        var t = now.TimeOfDay;
        bool Day(DateTime d) => Days.Count == 0 || Days.Contains((int)d.DayOfWeek);
        return from < to
            ? t >= from && t < to && Day(now)
            : (t >= from && Day(now)) || (t < to && Day(now.AddDays(-1)));
    }
}
