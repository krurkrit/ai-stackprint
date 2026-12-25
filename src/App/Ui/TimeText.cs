// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Globalization;

namespace AiStackprint.Ui;

/// <summary>A time as people say it: "Just now", "12 min ago", "3 h ago", "Yesterday 16:15", "Dec 23 09:40" (with the year when it is another).</summary>
internal static class TimeText
{
    public static string Of(DateTime at) => Of(at, DateTime.Now);

    public static string Of(DateTime at, DateTime now)
    {
        var c = CultureInfo.CurrentCulture;
        var ago = now - at;
        return ago < TimeSpan.FromMinutes(1) ? "Just now"
            : ago < TimeSpan.FromHours(1) ? $"{(int)ago.TotalMinutes} min ago"
            : at.Date == now.Date ? $"{(int)ago.TotalHours} h ago"
            : at.Date == now.Date.AddDays(-1) ? "Yesterday " + at.ToString("HH:mm", c)
            : at.ToString(at.Year == now.Year ? "MMM d HH:mm" : "MMM d, yyyy", c);
    }
}
