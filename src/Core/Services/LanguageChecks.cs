// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>
/// The texts of a language that do not fit the app's English. The app skips them one by one, so a language made for an older or newer version still works; the pull request check
/// (`docs/plan-languages.md`) uses the same rules, so both agree.
/// </summary>
public static class LanguageChecks
{
    public static IReadOnlyList<LanguageProblem> Run(LanguageFile file, IReadOnlyDictionary<string, EnglishText> english) =>
        [.. file.Strings.Select(s => (s.Key, Why: english.TryGetValue(s.Key, out var en) ? Problem(file.Locale, s.Value, en.Text) : "The app has no text with this id."))
            .Where(p => p.Why != null).Select(p => new LanguageProblem(p.Key, p.Why!))];

    /// <summary>Why <paramref name="text"/> cannot stand for <paramref name="english"/>, or null.</summary>
    internal static string? Problem(string locale, LanguageText text, LanguageText english)
    {
        if (text.Forms.Values.Any(string.IsNullOrWhiteSpace))
        {
            return "The text is empty.";
        }

        if (!english.Plural && text.Plural)
        {
            return "The English has no plural forms.";
        }

        IReadOnlyList<string> forms = english.Plural ? PluralRules.Forms(locale) ?? [PluralRules.Other] : [PluralRules.Other];
        if (forms.FirstOrDefault(f => !text.Forms.ContainsKey(f)) is { } missing)
        {
            return $"The plural form \"{missing}\" is missing.";
        }

        if (text.Forms.Keys.FirstOrDefault(f => !forms.Contains(f)) is { } extra)
        {
            return $"{locale} has no plural form \"{extra}\".";
        }

        return text.Forms.Select(f => Fits(locale, f.Key, f.Value, english)).FirstOrDefault(w => w != null);
    }

    private static string? Fits(string locale, string form, string text, LanguageText english)
    {
        var source = english.Forms[PluralRules.Other];
        var (want, has) = (LanguageText.Placeholders(source), LanguageText.Placeholders(text));
        if (has.FirstOrDefault(p => !want.Contains(p)) is { } unknown)
        {
            return $"{{{unknown}}} is not in the English.";
        }

        if (want.FirstOrDefault(p => !has.Contains(p) && !(p == LanguageText.Count && english.Plural && PluralRules.OneNumber(locale, form))) is { } missing)
        {
            return $"{{{missing}}} is missing.";
        }

        return text.Contains("://", StringComparison.Ordinal) && !source.Contains("://", StringComparison.Ordinal) ? "It has a link the English does not have." : null;
    }
}
