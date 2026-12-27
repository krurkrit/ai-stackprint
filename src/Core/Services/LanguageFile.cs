// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Globalization;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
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
    public const int MaxName = 60;
    /// <summary>The author of the languages that come with the project.</summary>
    public const string Contributors = "AI Stackprint contributors";

    private static readonly JsonDocumentOptions _read = new() { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };

    /// <summary>The language, or why the file cannot be used.</summary>
    public static (LanguageFile? File, Phrase? Error) Read(string json)
    {
        if (Encoding.UTF8.GetByteCount(json) > MaxBytes)
        {
            return (null, Phrase.Of("language.file.tooLarge"));
        }

        try
        {
            using var doc = JsonDocument.Parse(json, _read);
            return Read(doc.RootElement);
        }
        catch (JsonException e)
        {
            return (null, Phrase.Of("language.file.notJson", ("error", e.Message)));
        }
        catch (SaidException e)
        {
            return (null, e.Said);
        }
    }

    private static (LanguageFile? File, Phrase? Error) Read(JsonElement root)
    {
        if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty("version", out var v) || v.ValueKind != JsonValueKind.Number || !v.TryGetInt32(out var version) || version < 1)
        {
            return (null, Phrase.Of("language.file.noVersion"));
        }

        if (version > Version)
        {
            return (null, Phrase.Of("language.file.newer"));
        }

        var locale = Line(root, "locale");
        if (!LocaleForm().IsMatch(locale))
        {
            return (null, Phrase.Of("language.file.notLocale", ("locale", locale)));
        }

        if (PluralRules.Forms(locale) == null)
        {
            return (null, Phrase.Of("language.file.noRules", ("locale", locale)));
        }

        if (!root.TryGetProperty("strings", out var strings) || strings.ValueKind != JsonValueKind.Object)
        {
            return (null, Phrase.Of("language.file.noStrings"));
        }

        return (new(locale, Line(root, "name"), Line(root, "englishName"), Names(root), Texts(strings, (_, e) => Text(e))), null);
    }

    /// <summary>Every text by id; an id written twice is refused (JSON would keep one of them without a word).</summary>
    internal static Dictionary<string, LanguageText> Texts(JsonElement strings, Func<string, JsonElement, LanguageText?> read)
    {
        var all = new Dictionary<string, LanguageText>(StringComparer.Ordinal);
        foreach (var p in strings.EnumerateObject())
        {
            var text = read(p.Name, p.Value) ?? throw new SaidException(Phrase.Of("language.file.notText", ("id", p.Name)));
            if (text.Forms.Values.Any(Hidden))
            {
                throw new SaidException(Phrase.Of("language.file.hidden", ("id", p.Name)));
            }

            if (!all.TryAdd(p.Name, text))
            {
                throw new SaidException(Phrase.Of("language.file.twice", ("id", p.Name)));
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

    /// <summary>What was typed or pasted without what <see cref="Read(string)"/> refuses, so a save never makes a file that cannot be read again.</summary>
    public static string Clean(string typed) => string.Concat(typed.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n').Replace('\t', ' ').Where(c => !Hidden(c)));

    /// <summary>The file's text, in the order of its strings; letters of every language are written as they are.</summary>
    public string ToJson()
    {
        var strings = new JsonObject();
        foreach (var (id, text) in Strings)
        {
            strings[id] = text.Forms.Count == 1 ? text.Form(PluralRules.Other) : new JsonObject(text.Forms.Select(f => KeyValuePair.Create(f.Key, (JsonNode?)f.Value)));
        }

        var file = new JsonObject { ["version"] = Version, ["locale"] = Locale, ["name"] = Name, ["englishName"] = EnglishName };
        if (Authors.Count > 0)
        {
            file["authors"] = new JsonArray([.. Authors.Select(a => (JsonNode)a)]);
        }

        file["strings"] = strings;
        return file.ToJsonString(_write) + "\n";
    }

    private static readonly JsonSerializerOptions _write = new() { WriteIndented = true, NewLine = "\n", Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    private static string Line(JsonElement root, string key)
    {
        var s = root.TryGetProperty(key, out var e) && e.ValueKind == JsonValueKind.String ? e.GetString()!.Trim() : "";
        return s.Length is > 0 and <= MaxName && !s.Contains('\n') && !Hidden(s) ? s : throw new SaidException(Phrase.Of("language.file.line", ("key", key), ("max", MaxName)));
    }

    private static List<string> Names(JsonElement root)
    {
        if (!root.TryGetProperty("authors", out var a))
        {
            return [];   // a copy the user made
        }

        return AuthorsOf(a) ?? throw new SaidException(Phrase.Of("language.file.notAuthors"));
    }

    /// <summary>The names in a list of authors, as people want to be credited; null when it is not a list of names.</summary>
    internal static List<string>? AuthorsOf(JsonElement list) =>
        list.ValueKind == JsonValueKind.Array && list.EnumerateArray().All(n => n.ValueKind == JsonValueKind.String && IsName(n.GetString()!)) ? [.. list.EnumerateArray().Select(n => n.GetString()!)] : null;

    /// <summary>One line of plain text, short enough to show; no address.</summary>
    internal static bool IsName(string s) => s.Length <= MaxName && !string.IsNullOrWhiteSpace(s) && !s.Contains('\n') && !Hidden(s) && !s.Contains("://", StringComparison.Ordinal);

    /// <summary>Control characters (a line break is fine) and marks that turn the direction of the text, which can make it read differently from what it is.
    /// The zero-width space (U+200B) is allowed: it tells where a Thai line may end.</summary>
    private static bool Hidden(string s) => s.Any(Hidden);

    private static bool Hidden(char c) =>
        (char.IsControl(c) && c != '\n') || c is '\u200E' or '\u200F' or '\u061C' or '\uFEFF' || c is >= '\u202A' and <= '\u202E' || c is >= '\u2066' and <= '\u2069'
            || char.GetUnicodeCategory(c) is UnicodeCategory.LineSeparator or UnicodeCategory.ParagraphSeparator;

    [GeneratedRegex("^[a-z]{2,3}(-[A-Z][a-z]{3})?(-([A-Z]{2}|[0-9]{3}))?\\z")]
    private static partial Regex LocaleForm();
}
