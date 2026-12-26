// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>The windows of a limit in words ("5-hour", "Weekly", "Weekly · Opus"): the names the providers' readings carry stay the value everything compares and saves.</summary>
public static class LimitWords
{
    private const string Minutes = "-minute", Of = " · ";

    public static Phrase Window(string name)
    {
        var split = name.IndexOf(Of, StringComparison.Ordinal);
        return split > 0 ? Phrase.Dots(Window(name[..split]), Phrase.Raw(name[(split + Of.Length)..]))   // "Weekly · Opus": the model's name stays
            : name switch
            {
                "5-hour" => Phrase.Of("limits.window.fiveHour"),
                "Weekly" => Phrase.Of("limits.window.weekly"),
                "Daily" => Phrase.Of("limits.window.daily"),
                "Extra usage" => Phrase.Of("limits.window.extra"),
                "Premium requests" => Phrase.Of("limits.window.premium"),
                "Limit" => Phrase.Of("limits.window.other"),
                _ when name.EndsWith(Minutes, StringComparison.Ordinal) => Phrase.Of("limits.window.minutes", ("number", name[..^Minutes.Length])),
                _ => Phrase.Raw(name)
            };
    }

    /// <summary>The window's name inside a sentence ("the weekly limit").</summary>
    public static Phrase InText(string name) => IsWeekly(name)
        ? name.IndexOf(Of, StringComparison.Ordinal) is > 0 and var split ? Phrase.Dots(Phrase.Of("limits.window.weeklyInText"), Phrase.Raw(name[(split + Of.Length)..])) : Phrase.Of("limits.window.weeklyInText")
        : Window(name);

    public static bool IsWeekly(string name) => name == "Weekly" || name.StartsWith("Weekly" + Of, StringComparison.Ordinal);

    /// <summary>"2 d 15 h", "15 h" or "40 min".</summary>
    public static Phrase Span(TimeSpan t) => t.TotalHours >= 24 ? Phrase.Of("time.span.days", ("days", (int)t.TotalDays), ("hours", t.Hours))
        : t.TotalHours >= 1 ? Phrase.Of("time.span.hoursOnly", ("hours", (int)t.TotalHours))
        : Phrase.Of("time.span.minutes", ("minutes", Math.Max(1, t.Minutes)));

    /// <summary>"Sat 21:00".</summary>
    public static Phrase Day(DateTime t) => Phrase.Date(t, "date.weekdayTimeOnly");
}
