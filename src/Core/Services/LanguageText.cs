// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Text;
using System.Text.RegularExpressions;

namespace AiStackprint.Services;

/// <summary>One text of a language: its plural forms (<c>one</c>, <c>few</c>, <c>many</c>, <c>other</c>); a text without plurals has only <c>other</c>.</summary>
public sealed partial record LanguageText(IReadOnlyDictionary<string, string> Forms)
{
    /// <summary>The number that picks the plural form: <c>{count}</c>.</summary>
    public const string Count = "count";

    public LanguageText(string text) : this(new Dictionary<string, string> { [PluralRules.Other] = text }) { }

    public bool Plural => Forms.Count > 1;

    /// <summary>The text of a form; <c>other</c> when it has no such form.</summary>
    public string Form(string name) => Forms.TryGetValue(name, out var s) ? s : Forms[PluralRules.Other];

    /// <summary>The names between braces: <c>{count}</c> is "count".</summary>
    public static IReadOnlySet<string> Placeholders(string text) => Placeholder().Matches(text).Select(m => m.Groups[1].Value).ToHashSet(StringComparer.Ordinal);

    /// <summary>Puts the values in, in one pass: braces inside a value stay as they are, and a placeholder without a value too.</summary>
    internal static string Fill(string text, ReadOnlySpan<(string Name, object Value)> values)
    {
        var s = new StringBuilder(text.Length + 16);
        var at = 0;
        foreach (var m in Placeholder().EnumerateMatches(text))
        {
            var name = text.AsSpan(m.Index + 1, m.Length - 2);
            foreach (var (key, value) in values)
            {
                if (name.SequenceEqual(key))
                {
                    s.Append(text, at, m.Index - at).Append(value is int or long ? ((IFormattable)value).ToString("N0", null) : value);
                    at = m.Index + m.Length;
                    break;
                }
            }
        }

        return s.Append(text, at, text.Length - at).ToString();
    }

    [GeneratedRegex("\\{([a-z][A-Za-z0-9]*)\\}")]
    private static partial Regex Placeholder();
}
