// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Collections.Frozen;

namespace AiStackprint.Services;

/// <summary>The texts the app shows: a language's where it has a usable one, else English. Made once per language, so a lookup is one dictionary read.</summary>
public sealed partial class Texts
{
    private sealed record Entry(LanguageText Text, Func<long, string> Form);

    private readonly FrozenDictionary<string, Entry> _all;

    /// <param name="language">null: English.</param>
    public Texts(LanguageFile? language) : this(language, EnglishTexts.All) { }

    internal Texts(LanguageFile? language, IReadOnlyDictionary<string, EnglishText> english)
    {
        var en = PluralRules.Picker(EnglishTexts.Locale);
        var own = language == null ? en : PluralRules.Picker(language.Locale);
        // An English text keeps the English plural rule, also inside another language
        _all = english.ToFrozenDictionary(e => e.Key, e =>
            language != null && language.Strings.TryGetValue(e.Key, out var t) && LanguageChecks.Problem(language.Locale, t, e.Value.Text) == null ? new Entry(t, own) : new Entry(e.Value.Text, en), StringComparer.Ordinal);
    }

    /// <summary>The text with its values in place; <c>count</c> also picks the plural form. A whole number is written as "1,234". An id that does not exist shows as itself.</summary>
    public string Get(string id, params ReadOnlySpan<(string Name, object Value)> values)
    {
        if (!_all.TryGetValue(id, out var e))
        {
            return id;
        }

        if (Said(values) is { } said)
        {
            return Get(id, said);
        }

        if (values.IsEmpty)
        {
            return e.Text.Form(PluralRules.Other);
        }

        var form = PluralRules.Other;
        if (e.Text.Plural)
        {
            foreach (var (name, value) in values)
            {
                if (name == LanguageText.Count)
                {
                    form = e.Form(Convert.ToInt64(value, null));
                }
            }
        }

        return LanguageText.Fill(e.Text.Form(form), values);
    }

    /// <summary>The values with each phrase among them as words in this language; null when there is none.</summary>
    private (string, object)[]? Said(ReadOnlySpan<(string Name, object Value)> values)
    {
        (string Name, object Value)[]? said = null;
        for (var i = 0; i < values.Length; i++)
        {
            if (values[i].Value is Phrase p)
            {
                said ??= values.ToArray();
                said[i].Value = p.In(this);
            }
        }

        return said;
    }
}
