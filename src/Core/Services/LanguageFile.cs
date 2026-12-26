// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace AiStackprint.Services;

/// <summary>
/// One language: <c>languages/&lt;locale&gt;.json</c>, or a copy the user made. <see cref="Read(string)"/> refuses a file that is broken as a whole; a single text that does not fit the
/// app's English is found by <see cref="LanguageChecks"/> and only that text shows in English.
/// </summary>
public sealed partial record LanguageFile(string Locale, string Name, string EnglishName, IReadOnlyList<string> Authors, IReadOnlyDictionary<string, LanguageText> Strings)
{
    /// <summary>The format version this app reads.</summary>
    public const int Version = 1;
    public const int MaxBytes = 1024 * 1024;
    private const int MaxName = 60;

    private static readonly JsonDocumentOptions _read = new() { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };

    /// <summary>The language, or why the file cannot be used.</summary>
    public static (LanguageFile? File, string? Error) Read(string json)
    {
        if (Encoding.UTF8.GetByteCount(json) > MaxBytes)
        {
            return (null, "The file is larger than 1 MB.");
        }

        try
        {
            using var doc = JsonDocument.Parse(json, _read);
            return Read(doc.RootElement);
        }
        catch (JsonException e)
        {
            return (null, "The file is not valid JSON: " + e.Message);
        }
        catch (FormatException e)
        {
            return (null, e.Message);
        }
    }

    private static (LanguageFile? File, string? Error) Read(JsonElement root)
    {
        if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty("version", out var v) || v.ValueKind != JsonValueKind.Number || !v.TryGetInt32(out var version) || version < 1)
        {
            return (null, "The file has no version.");
        }

        if (version > Version)
        {
            return (null, "Needs a newer AI Stackprint.");
        }

        var locale = Line(root, "locale");
        if (!LocaleForm().IsMatch(locale))
        {
            return (null, $"\"{locale}\" is not a locale such as fr or fr-CA.");
        }

        if (PluralRules.Forms(locale) == null)
        {
            return (null, $"The app does not support {locale} yet.");
        }

        if (!root.TryGetProperty("strings", out var strings) || strings.ValueKind != JsonValueKind.Object)
        {
            return (null, "The file has no strings.");
        }

        return (new(locale, Line(root, "name"), Line(root, "englishName"), Names(root), Texts(strings, (_, e) => Text(e))), null);
    }

    /// <summary>Every text by id; an id written twice is refused (JSON would keep one of them without a word).</summary>
    internal static Dictionary<string, LanguageText> Texts(JsonElement strings, Func<string, JsonElement, LanguageText?> read)
    {
        var all = new Dictionary<string, LanguageText>(StringComparer.Ordinal);
        foreach (var p in strings.EnumerateObject())
        {
            var text = read(p.Name, p.Value) ?? throw new FormatException($"{p.Name} is not a text.");
            if (text.Forms.Values.Any(Hidden))
            {
                throw new FormatException($"{p.Name} has control or hidden direction characters.");
            }

            if (!all.TryAdd(p.Name, text))
            {
                throw new FormatException($"{p.Name} is there twice.");
            }
        }

        return all;
    }

    /// <summary>A text, or its plural forms; null when it is neither.</summary>
    internal static LanguageText? Text(JsonElement e)
    {
        if (e.ValueKind == JsonValueKind.String)
        {
            return new(e.GetString()!);
        }

        if (e.ValueKind != JsonValueKind.Object || !e.TryGetProperty(PluralRules.Other, out _))
        {
            return null;
        }

        var forms = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var f in e.EnumerateObject())
        {
            if (f.Value.ValueKind != JsonValueKind.String || !forms.TryAdd(f.Name, f.Value.GetString()!))
            {
                return null;
            }
        }

        return new(forms);
    }

    private static string Line(JsonElement root, string key)
    {
        var s = root.TryGetProperty(key, out var e) && e.ValueKind == JsonValueKind.String ? e.GetString()!.Trim() : "";
        return s.Length is > 0 and <= MaxName && !s.Contains('\n') && !Hidden(s) ? s : throw new FormatException($"The file needs a {key} of at most {MaxName} characters.");
    }

    private static List<string> Names(JsonElement root)
    {
        if (!root.TryGetProperty("authors", out var a))
        {
            return [];   // a copy the user made
        }

        return a.ValueKind == JsonValueKind.Array && a.EnumerateArray().All(n => n.ValueKind == JsonValueKind.String && GitHubName().IsMatch(n.GetString()!))
            ? [.. a.EnumerateArray().Select(n => n.GetString()!)]
            : throw new FormatException("authors is not a list of GitHub names.");
    }

    /// <summary>Control characters (a line break is fine) and marks that turn the direction of the text, which can make it read differently from what it is.
    /// The zero-width space (U+200B) is allowed: it tells where a Thai line may end.</summary>
    private static bool Hidden(string s) =>
        s.Any(c => (char.IsControl(c) && c != '\n') || c is '\u200E' or '\u200F' or '\u061C' or '\uFEFF' || c is >= '\u202A' and <= '\u202E' || c is >= '\u2066' and <= '\u2069'
            || char.GetUnicodeCategory(c) is UnicodeCategory.LineSeparator or UnicodeCategory.ParagraphSeparator);

    [GeneratedRegex("^[a-z]{2,3}(-[A-Z][a-z]{3})?(-([A-Z]{2}|[0-9]{3}))?\\z")]
    private static partial Regex LocaleForm();

    [GeneratedRegex("^[A-Za-z0-9-]{1,39}\\z")]
    private static partial Regex GitHubName();
}
