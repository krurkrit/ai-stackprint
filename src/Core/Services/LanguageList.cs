// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Globalization;
using System.Reflection;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace AiStackprint.Services;

/// <summary>
/// The languages this project offers: <c>languages/index.json</c>, written by an Action after a language is merged. One copy is built in, so the page needs no request;
/// <see cref="LanguageUpdate"/> reads the current one.
/// </summary>
public sealed partial record LanguageList(IReadOnlyList<LanguageEntry> Languages)
{
    /// <summary>The format version this app reads.</summary>
    public const int Version = 1;
    public const int MaxBytes = 500_000;

    private static readonly Lazy<LanguageList> _builtIn = new(() =>
    {
        using var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("languages/index.json")!;
        using var r = new StreamReader(s);
        return Read(r.ReadToEnd()).List!;
    });

    /// <summary>The list as it was when the app was built.</summary>
    public static LanguageList BuiltIn => _builtIn.Value;

    /// <summary>The list, or why it cannot be used. A language this app cannot show (no plural rule for it yet) is only left out; an entry of a wrong form refuses the list.</summary>
    public static (LanguageList? List, Phrase? Error) Read(string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty("version", out var v) || v.ValueKind != JsonValueKind.Number || !v.TryGetInt32(out var version) || version < 1)
            {
                return (null, Phrase.Of("language.list.unexpected"));
            }

            if (version > Version)
            {
                return (null, Phrase.Of("language.file.newer"));
            }

            if (!root.TryGetProperty("languages", out var all) || all.ValueKind != JsonValueKind.Array)
            {
                return (null, Phrase.Of("language.list.unexpected"));
            }

            var read = all.EnumerateArray().Select(Entry).ToList();
            return read.Contains(null) || read.DistinctBy(e => e!.File, StringComparer.OrdinalIgnoreCase).Count() != read.Count
                ? (null, Phrase.Of("language.list.unexpected"))
                : (new([.. read.OfType<LanguageEntry>().Where(e => e.Id != EnglishTexts.Locale && PluralRules.Forms(e.Locale) != null)]), null);
        }
        catch (JsonException) { return (null, Phrase.Of("language.list.unexpected")); }
    }

    /// <summary>The list with the later change; <paramref name="read"/> (from GitHub) when both are as new. Either can be: a new app version has a newer list built in.</summary>
    public static LanguageList Newer(LanguageList builtIn, LanguageList? read) => read != null && read.Last >= builtIn.Last ? read : builtIn;

    private DateOnly Last => Languages.Count == 0 ? DateOnly.MinValue : Languages.Max(l => l.Date);

    /// <summary>The locale a language file's name says, or null when it is not the name of one.</summary>
    public static string? LocaleOf(string file) => FileName().Match(file) is { Success: true } m ? m.Groups[1].Value : null;

    private static LanguageEntry? Entry(JsonElement e)
    {
        if (e.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        var (file, locale, name, english) = (Text(e, "file"), Text(e, "locale"), Text(e, "name"), Text(e, "englishName"));
        var (texts, size, commit, sha) = (Number(e, "texts"), Number(e, "size"), Text(e, "commit"), Text(e, "sha256"));
        return LocaleOf(file) is { } said && said == locale && Named(name) && Named(english) && texts >= 0 && size is > 0 and <= LanguageFile.MaxBytes && Commit().IsMatch(commit) && Sha256().IsMatch(sha)
            && DateOnly.TryParseExact(Text(e, "date"), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
            ? new(file, locale, name, english, texts, size, date, commit, sha)
            : null;
    }

    private static bool Named(string s) => s.Length is > 0 and <= LanguageFile.MaxName && !s.Contains('\n') && LanguageFile.Clean(s) == s;

    private static string Text(JsonElement e, string key) => e.TryGetProperty(key, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString()! : "";

    private static int Number(JsonElement e, string key) => e.TryGetProperty(key, out var v) && v.ValueKind == JsonValueKind.Number && v.TryGetInt32(out var n) ? n : -1;

    [GeneratedRegex("^([a-z]{2,3}(?:-[A-Z][a-z]{3})?(?:-(?:[A-Z]{2}|[0-9]{3}))?)(?:\\.[a-z][a-z0-9-]{0,19})?\\.json\\z")]
    private static partial Regex FileName();

    [GeneratedRegex("^[0-9a-f]{40}\\z")]
    private static partial Regex Commit();

    [GeneratedRegex("^[0-9a-f]{64}\\z")]
    private static partial Regex Sha256();
}
