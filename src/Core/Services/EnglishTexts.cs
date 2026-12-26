// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Reflection;
using System.Text.Json;

namespace AiStackprint.Services;

/// <summary>
/// The app's English texts by id, from the built-in <c>default/strings.json</c>: the source of every language and what shows where one has no text. An entry is a text, its plural
/// forms, or an object with <c>text</c> (either of them) and <c>note</c> or <c>safety</c>.
/// </summary>
public static class EnglishTexts
{
    public const string Locale = "en";

    private static readonly Lazy<IReadOnlyDictionary<string, EnglishText>> _all = new(Load);

    public static IReadOnlyDictionary<string, EnglishText> All => _all.Value;

    /// <summary>English as a language file: what a copy of English starts with.</summary>
    public static LanguageFile File => new(Locale, "English", "English", [], All.ToDictionary(t => t.Key, t => t.Value.Text, StringComparer.Ordinal));

    private static Dictionary<string, EnglishText> Load()
    {
        using var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("default/strings.json")!;
        using var doc = JsonDocument.Parse(s, new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
        return Read(doc.RootElement.GetProperty("strings"));
    }

    internal static Dictionary<string, EnglishText> Read(JsonElement strings)
    {
        var all = new Dictionary<string, EnglishText>(StringComparer.Ordinal);
        LanguageFile.Texts(strings, (id, e) =>
        {
            var full = e.ValueKind == JsonValueKind.Object && e.TryGetProperty("text", out _);
            var text = LanguageFile.Text(full ? e.GetProperty("text") : e);
            if (text != null)
            {
                all[id] = new(text, full && e.TryGetProperty("note", out var n) ? n.GetString() : null, full && e.TryGetProperty("safety", out var y) && y.GetBoolean());
            }

            return text;
        });
        return all;
    }
}
