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

    /// <summary>Shows another language (null: English). The caller applies <see cref="Theme.Appearance"/> after it, for the font, and rebuilds the page.</summary>
    public static void Use(LanguageFile? language)
    {
        _texts = new(language);
        Locale = language?.Locale ?? EnglishTexts.Locale;
    }
}
