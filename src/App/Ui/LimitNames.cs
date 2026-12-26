// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

namespace AiStackprint.Ui;

/// <summary>The windows of a limit as shown ("5-hour", "Weekly", "Weekly · Opus"): the names the providers' readings carry stay the value everything compares and saves.</summary>
internal static class LimitNames
{
    public static string Window(string name) => T.Get(LimitWords.Window(name));

    /// <summary>The window's name inside a sentence ("the weekly limit").</summary>
    public static string InText(string name) => T.Get(LimitWords.InText(name));

    /// <summary>"2 d 4 h", "3 h 12 min", "5 min".</summary>
    public static string Span(TimeSpan t) => t.TotalDays >= 1 ? T.Get("time.span.days", ("days", (int)t.TotalDays), ("hours", t.Hours))
        : t.TotalHours >= 1 ? T.Get("time.span.hours", ("hours", (int)t.TotalHours), ("minutes", t.Minutes))
        : T.Get("time.span.minutes", ("minutes", Math.Max(1, t.Minutes)));
}
