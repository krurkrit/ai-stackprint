// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Ui;

/// <summary>A time as people say it: "Just now", "12 min ago", "3 h ago", "Yesterday 16:15", "Dec 23 09:40" (with the year when it is another).</summary>
internal static class TimeText
{
    public static string Of(DateTime at) => Of(at, DateTime.Now);

    public static string Of(DateTime at, DateTime now)
    {
        var ago = now - at;
        return ago < TimeSpan.FromMinutes(1) ? T.Get("time.justNow")
            : ago < TimeSpan.FromHours(1) ? T.Get("time.minutesAgo", ("count", (int)ago.TotalMinutes))
            : at.Date == now.Date ? T.Get("time.hoursAgo", ("count", (int)ago.TotalHours))
            : at.Date == now.Date.AddDays(-1) ? T.Get("time.yesterday", ("time", at.ToString("HH:mm", null)))
            : T.Date(at, at.Year == now.Year ? "date.dayTime" : "date.dayYear");
    }
}
