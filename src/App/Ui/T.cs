// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Globalization;

using AiStackprint.Services;

namespace AiStackprint.Ui;

/// <summary>
/// The texts on screen, by id (<c>default/strings.json</c>): <c>T.Get("projects.title")</c>, <c>T.Get("health.warnings", ("count", n))</c>. English until <see cref="Use"/>.
/// Read a text when the control is built, never into a static field: it would stay in the language of the start.
/// </summary>
internal static class T
{
    private static Texts _texts = new(null);
    private static DateTimeFormatInfo? _dates;

    /// <summary>The locale on screen.</summary>
    public static string Locale { get; private set; } = EnglishTexts.Locale;

    public static string Get(string id, params ReadOnlySpan<(string Name, object Value)> values) => _texts.Get(id, values);

    /// <summary>A text made in Core.</summary>
    public static string Get(Phrase said) => said.In(_texts);

    /// <summary>Why something failed: the app's own reason in the language on screen, else what the system says.</summary>
    public static string Error(Exception e) => e is SaidException s ? Get(s.Said) : e.Message;

    /// <summary>A note made in Core, "" when there is none.</summary>
    public static string Said(Phrase? said) => said?.In(_texts) ?? "";

    /// <summary>A date in the pattern with this id (<c>date.day</c>), with the language's month and day names. A pattern .NET cannot read gives the English one.</summary>
    public static string Date(DateTime at, string patternId)
    {
        _dates ??= Names();
        try { return at.ToString(Get(patternId), _dates); }
        catch (FormatException) { return at.ToString(EnglishTexts.All[patternId].Text.Form(PluralRules.Other), _dates); }
    }

    /// <summary>A weekday's short name ("Mon").</summary>
    public static string Weekday(DayOfWeek day) => (_dates ??= Names()).GetAbbreviatedDayName(day);

    /// <summary>.NET has no month and day names here (InvariantGlobalization), so they are texts: lists with commas, used only when they have the right length.</summary>
    private static DateTimeFormatInfo Names()
    {
        static string[]? List(string id, int count) => Get(id).Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries) is { } l && l.Length == count ? l : null;
        var f = (DateTimeFormatInfo)DateTimeFormatInfo.InvariantInfo.Clone();
        if (List("date.months", 12) is { } months)
        {
            f.MonthNames = f.MonthGenitiveNames = [.. months, ""];
        }

        if (List("date.months.short", 12) is { } shortMonths)
        {
            f.AbbreviatedMonthNames = f.AbbreviatedMonthGenitiveNames = [.. shortMonths, ""];
        }

        f.DayNames = List("date.days", 7) ?? f.DayNames;
        f.AbbreviatedDayNames = List("date.days.short", 7) ?? f.AbbreviatedDayNames;
        return f;
    }

    /// <summary>Shows another language (null: English). The caller applies <see cref="Theme.Appearance"/> after it, for the font, and rebuilds the page.</summary>
    public static void Use(LanguageFile? language)
    {
        _texts = new(language);
        _dates = null;
        Locale = language?.Locale ?? EnglishTexts.Locale;
    }
}
