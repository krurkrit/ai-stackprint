// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Ui;

/// <summary>The windows of a limit as shown ("5-hour", "Weekly", "Weekly · Opus"): the names the providers' readings carry stay the value everything compares and saves.</summary>
internal static class LimitNames
{
    private const string Minutes = "-minute";

    public static string Window(string name)
    {
        var split = name.IndexOf(" · ", StringComparison.Ordinal);
        if (split > 0)
        {
            return Window(name[..split]) + name[split..];   // "Weekly · Opus": the model's name stays
        }

        return name switch
        {
            "5-hour" => T.Get("limits.window.fiveHour"),
            "Weekly" => T.Get("limits.window.weekly"),
            "Daily" => T.Get("limits.window.daily"),
            "Extra usage" => T.Get("limits.window.extra"),
            "Limit" => T.Get("limits.window.other"),
            _ when name.EndsWith(Minutes, StringComparison.Ordinal) => T.Get("limits.window.minutes", ("number", name[..^Minutes.Length])),
            _ => name
        };
    }

    /// <summary>The window's name inside a sentence ("the weekly limit").</summary>
    public static string InText(string name) => name == "Weekly" ? T.Get("limits.window.weeklyInText") : Window(name);

    /// <summary>"2 d 4 h", "3 h 12 min", "5 min".</summary>
    public static string Span(TimeSpan t) => t.TotalDays >= 1 ? T.Get("time.span.days", ("days", (int)t.TotalDays), ("hours", t.Hours))
        : t.TotalHours >= 1 ? T.Get("time.span.hours", ("hours", (int)t.TotalHours), ("minutes", t.Minutes))
        : T.Get("time.span.minutes", ("minutes", Math.Max(1, t.Minutes)));
}
