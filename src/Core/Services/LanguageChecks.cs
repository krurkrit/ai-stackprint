// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>
/// The texts of a language that do not fit the app's English. The app skips them one by one, so a language made for an older or newer version still works; the pull request check
/// (`docs/history/plan-languages.md`) uses the same rules, so both agree.
/// </summary>
public static class LanguageChecks
{
    public static IReadOnlyList<LanguageProblem> Run(LanguageFile file, IReadOnlyDictionary<string, EnglishText> english) =>
        [.. file.Strings.Select(s => (s.Key, Why: english.TryGetValue(s.Key, out var en) ? Problem(file.Locale, s.Value, en.Text) : Phrase.Of("language.text.unknown")))
            .Where(p => p.Why != null).Select(p => new LanguageProblem(p.Key, p.Why!))];

    /// <summary>Why <paramref name="text"/> cannot stand for <paramref name="english"/>, or null.</summary>
    internal static Phrase? Problem(string locale, LanguageText text, LanguageText english)
    {
        if (text.Forms.Values.Any(string.IsNullOrWhiteSpace))
        {
            return Phrase.Of("language.text.empty");
        }

        if (!english.Plural && text.Plural)
        {
            return Phrase.Of("language.text.noPlural");
        }

        IReadOnlyList<string> forms = english.Plural ? PluralRules.Forms(locale) ?? [PluralRules.Other] : [PluralRules.Other];
        if (forms.FirstOrDefault(f => !text.Forms.ContainsKey(f)) is { } missing)
        {
            return Phrase.Of("language.text.formMissing", ("form", missing));
        }

        if (text.Forms.Keys.FirstOrDefault(f => !forms.Contains(f)) is { } extra)
        {
            return Phrase.Of("language.text.formExtra", ("locale", locale), ("form", extra));
        }

        return text.Forms.Select(f => Fits(locale, f.Key, f.Value, english)).FirstOrDefault(w => w != null);
    }

    private static Phrase? Fits(string locale, string form, string text, LanguageText english)
    {
        var source = english.Forms[PluralRules.Other];
        var (want, has) = (LanguageText.Placeholders(source), LanguageText.Placeholders(text));
        if (has.FirstOrDefault(p => !want.Contains(p)) is { } unknown)
        {
            return Phrase.Of("language.text.placeholderUnknown", ("name", "{" + unknown + "}"));
        }

        if (want.FirstOrDefault(p => !has.Contains(p) && !(p == LanguageText.Count && english.Plural && PluralRules.OneNumber(locale, form))) is { } missing)
        {
            return Phrase.Of("language.text.placeholderMissing", ("name", "{" + missing + "}"));
        }

        return text.Contains("://", StringComparison.Ordinal) && !source.Contains("://", StringComparison.Ordinal) ? Phrase.Of("language.text.link") : null;
    }
}
