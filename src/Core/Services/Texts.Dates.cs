// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Globalization;

namespace AiStackprint.Services;

/// <summary>Dates with the language's month and day names.</summary>
public sealed partial class Texts
{
    private DateTimeFormatInfo? _dates;

    /// <summary>A date in the pattern with this id (<c>date.day</c>), with the language's month and day names. A pattern .NET cannot read gives the English one.</summary>
    public string Date(DateTime at, string patternId)
    {
        _dates ??= Names();
        try { return at.ToString(Get(patternId), _dates); }
        catch (FormatException) { return at.ToString(EnglishTexts.All[patternId].Text.Form(PluralRules.Other), _dates); }
    }

    /// <summary>A weekday's short name ("Mon").</summary>
    public string Weekday(DayOfWeek day) => (_dates ??= Names()).GetAbbreviatedDayName(day);

    /// <summary>.NET has no month and day names here (InvariantGlobalization), so they are texts: lists with commas, used only when they have the right length.</summary>
    private DateTimeFormatInfo Names()
    {
        string[]? List(string id, int count) => Get(id).Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries) is { } l && l.Length == count ? l : null;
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
}
