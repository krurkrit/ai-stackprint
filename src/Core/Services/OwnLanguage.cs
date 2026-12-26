// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>
/// A language of the user's own: a copy of another one, or a file they added (<see cref="OwnLanguages"/>). It keeps the texts as they were when it was made
/// (<see cref="Source"/>), so the editor can say what changed and put a text back. Nothing here is ever checked against GitHub.
/// </summary>
public sealed class OwnLanguage
{
    private readonly Dictionary<string, LanguageText> _strings;
    private readonly LanguageFile _file;

    internal OwnLanguage(string id, string path, LanguageFile file, LanguageFile source, string? stamp)
    {
        (Id, Path, _file, Source, Stamp) = (id, path, file, source, stamp);
        _strings = new(file.Strings, StringComparer.Ordinal);
    }

    /// <summary>The file's name without its ending.</summary>
    public string Id { get; }
    public string Path { get; }
    /// <summary>What it was copied from, with the texts as they were then.</summary>
    public LanguageFile Source { get; }
    /// <summary>The file on disk as it was last read or written.</summary>
    internal string? Stamp { get; set; }

    public string Name => _file.Name;
    public string Locale => _file.Locale;

    /// <summary>The language as it is now.</summary>
    public LanguageFile File => _file with { Strings = new Dictionary<string, LanguageText>(_strings, StringComparer.Ordinal) };

    /// <summary>The text of an id, or null when it has none (English shows).</summary>
    public LanguageText? Text(string id) => _strings.GetValueOrDefault(id);

    /// <summary>The forms a text needs in this language: one, or a plural form each.</summary>
    public IReadOnlyList<string> Forms(string id) => EnglishTexts.All[id].Text.Plural ? PluralRules.Forms(Locale) ?? [PluralRules.Other] : [PluralRules.Other];

    /// <summary>Changes one form of a text; with every form empty the text is gone, so English shows.</summary>
    public void Set(string id, string form, string typed)
    {
        var forms = Forms(id).ToDictionary(f => f, f => f == form ? LanguageFile.Clean(typed) : Text(id)?.Forms.GetValueOrDefault(f) ?? "");
        if (forms.Values.All(string.IsNullOrWhiteSpace))
        {
            _strings.Remove(id);
            return;
        }

        _strings[id] = new(forms);
    }

    /// <summary>The text as it was when the language was made.</summary>
    public void Reset(string id)
    {
        if (Source.Strings.TryGetValue(id, out var was))
        {
            _strings[id] = was;
        }
        else
        {
            _strings.Remove(id);
        }
    }

    public bool Changed(string id) => !Same(Text(id), Source.Strings.GetValueOrDefault(id));

    /// <summary>It has no text, so English shows: an app version later than the copy added it, or it was never translated.</summary>
    public bool Missing(string id) => !_strings.ContainsKey(id);

    /// <summary>Why the text cannot be used, so English shows; null when it can, or when there is none.</summary>
    public Phrase? Problem(string id) => Text(id) is { } t ? LanguageChecks.Problem(Locale, t, EnglishTexts.All[id].Text) : null;

    /// <summary>Made empty here, to translate (<see cref="OwnLanguages.Start"/>).</summary>
    public bool Started => Source.Strings.Count == 0;

    public int ChangedCount => EnglishTexts.All.Keys.Count(Changed);
    /// <summary>Texts that show; the others show in English.</summary>
    public int UsableCount => EnglishTexts.All.Keys.Count(id => !Missing(id) && Problem(id) == null);
    public int MissingCount => EnglishTexts.All.Keys.Count(Missing);

    private static bool Same(LanguageText? a, LanguageText? b) =>
        ReferenceEquals(a, b) || (a != null && b != null && a.Forms.Count == b.Forms.Count && a.Forms.All(f => b.Forms.TryGetValue(f.Key, out var t) && t == f.Value));
}
