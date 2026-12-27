// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

namespace AiStackprint.Ui;

/// <summary>
/// The texts on screen, by id (<c>default/strings.json</c>): <c>T.Get("projects.title")</c>, <c>T.Get("health.warnings", ("count", n))</c>. English until <see cref="Use"/>.
/// Read a text when the control is built, never into a static field: it would stay in the language of the start.
/// </summary>
internal static class T
{
    private static Texts _texts = new(null);

    /// <summary>The locale on screen.</summary>
    public static string Locale { get; private set; } = EnglishTexts.Locale;

    public static string Get(string id, params ReadOnlySpan<(string Name, object Value)> values) => _texts.Get(id, values);

    /// <summary>A text made in Core.</summary>
    public static string Get(Phrase said) => said.In(_texts);

    /// <summary>Why something failed: the app's own reason in the language on screen, else what the system says.</summary>
    public static string Error(Exception e) => e is SaidException s ? Get(s.Said) : e.Message;

    /// <summary>A note made in Core, "" when there is none.</summary>
    public static string Said(Phrase? said) => said?.In(_texts) ?? "";

    /// <summary>A date in the pattern with this id (<c>date.day</c>), with the language's month and day names.</summary>
    public static string Date(DateTime at, string patternId) => _texts.Date(at, patternId);

    /// <summary>A weekday's short name ("Mon").</summary>
    public static string Weekday(DayOfWeek day) => _texts.Weekday(day);

    /// <summary>Shows the language the settings name; English when it is not there or cannot be read.</summary>
    public static void Choose(Models.Settings s) => Use(OwnLanguages.Mine.Chosen(s.Language)?.File ?? LanguagePacks.Mine.Find(s.Language));

    /// <summary>Shows another language (null: English). The caller applies <see cref="Theme.Appearance"/> after it, for the font, and rebuilds the page.</summary>
    public static void Use(LanguageFile? language)
    {
        _texts = new(language);
        Locale = language?.Locale ?? EnglishTexts.Locale;
    }
}
