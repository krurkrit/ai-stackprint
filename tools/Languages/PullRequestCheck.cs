// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

namespace AiStackprint.Languages;

/// <summary>
/// The rules for a pull request with languages (<c>docs/history/plan-languages.md</c>): only language files, each one readable, and every text it adds or changes fits the English. The same
/// problem in a text that was there already is a warning: the English moved on, not the translator.
/// </summary>
internal static class PullRequestCheck
{
    private const string PlainFile = "100644";
    private const int LongRun = 40;   // letters without a place to break; a Thai word is rarely over 15

    public static CheckResult Run(IReadOnlyList<ChangedFile> files, string author)
    {
        var errors = new List<string>();
        var results = new List<FileResult>();
        foreach (var f in files)
        {
            if (Refused(f) is { } why)
            {
                errors.Add($"{f.Path}: {why}");
            }
            else
            {
                results.Add(Check(f, author));
            }
        }

        return new(errors, results);
    }

    private static string? Refused(ChangedFile f) => f switch
    {
        { Path: LanguagePath.Index } => "Leave this file out: it is written after the merge.",
        _ when LanguagePath.Locale(f.Path) == null => "A pull request with a language changes only languages/<locale>.json (or <locale>.<variant>.json).",
        _ when f.Path == LanguagePath.Folder + EnglishTexts.Locale + ".json" => "English is built in: its texts are in default/strings.json.",
        { Status: 'D' } => "A language is not deleted or renamed in a pull request; ask in an issue.",
        { Mode: not PlainFile } => "This is not a plain file.",
        { Size: > LanguageFile.MaxBytes } => "The file is larger than 1 MB.",
        _ => null
    };

    private static FileResult Check(ChangedFile f, string author)
    {
        var (file, why) = LanguageReader.Read(f.Path, f.After!);
        if (file == null)
        {
            return new(f.Path, null, 0, [why!], [], [], []);
        }

        var english = EnglishTexts.All;
        var before = f.Before == null ? null : LanguageReader.Read(f.Path, f.Before).File;
        var changes = Changes(before, file);
        var changed = changes.Select(c => c.Id).ToHashSet(StringComparer.Ordinal);
        var problems = LanguageChecks.Run(file, english);
        List<string> errors = [.. problems.Where(p => changed.Contains(p.Id)).Select(Line)];
        List<string> warnings = [.. Lost(before, file, changes), .. problems.Where(p => !changed.Contains(p.Id)).Select(p => Line(p) + " (not changed here)")];
        if (!file.Authors.Contains(author, StringComparer.OrdinalIgnoreCase))
        {
            warnings.Add($"{author} is not in the file's authors: add this or another name to be credited.");
        }

        var same = changes.Where(c => c is { Now: { } now, English: { } en } && now.Forms.Values.All(en.Forms.Values.Contains)).Select(c => c.Id).ToList();
        if (same.Count > 0 && !file.Locale.StartsWith("en", StringComparison.Ordinal))
        {
            warnings.Add($"Same as the English ({same.Count}); leave out what is not translated: {string.Join(", ", same)}");
        }

        var runs = changes.Where(c => c.Now?.Forms.Values.Any(HasLongRun) == true).Select(c => c.Id).ToList();
        if (runs.Count > 0)
        {
            warnings.Add($"No place to break the line in {LongRun} letters or more ({runs.Count}); put a zero-width space (U+200B) between words: {string.Join(", ", runs)}");
        }

        return new(f.Path, file, file.Strings.Count - problems.Count, errors, warnings, changes, [.. english.Keys.Where(id => !file.Strings.ContainsKey(id))]);
    }

    /// <summary>What an older app, or a copy under another name, changes without the translator noticing.</summary>
    private static IEnumerable<string> Lost(LanguageFile? before, LanguageFile now, List<TextChange> changes)
    {
        var gone = changes.Where(c => c is { Now: null, English: not null }).Select(c => c.Id).ToList();
        if (gone.Count > 0)
        {
            yield return $"Takes away {gone.Count} translated texts the app still has (exported from an older version?): {string.Join(", ", gone)}";
        }

        var was = before == null ? LanguageLocale.All.Where(l => l.Locale == now.Locale).Select(l => (l.Name, l.EnglishName)).FirstOrDefault((now.Name, now.EnglishName)) : (before.Name, before.EnglishName);
        if (was != (now.Name, now.EnglishName))
        {
            yield return $"The language is named {now.Name} · {now.EnglishName}, {(before == null ? "usually" : "before")} {was.Item1} · {was.Item2}.";
        }

        var left = before?.Authors.Except(now.Authors, StringComparer.OrdinalIgnoreCase).ToList() ?? [];
        if (left.Count > 0)
        {
            yield return $"No longer in authors: {string.Join(", ", left)}";
        }
    }

    private static string Line(LanguageProblem p) => $"{p.Id}: {p.Why.English}";

    /// <summary>The texts that differ, those that ask before something is sent, changed or deleted first; each group in the order of the English.</summary>
    private static List<TextChange> Changes(LanguageFile? before, LanguageFile now)
    {
        var english = EnglishTexts.All;
        var ids = english.Keys.Concat(now.Strings.Keys).Concat(before?.Strings.Keys ?? []).Distinct(StringComparer.Ordinal);
        return [.. ids.Select(id => (Id: id, Before: before?.Strings.GetValueOrDefault(id), Now: now.Strings.GetValueOrDefault(id))).Where(t => !Same(t.Before, t.Now))
            .Select(t => new TextChange(t.Id, english.GetValueOrDefault(t.Id)?.Safety == true, english.GetValueOrDefault(t.Id)?.Text, t.Before, t.Now)).OrderBy(c => !c.Safety)];
    }

    private static bool Same(LanguageText? a, LanguageText? b) =>
        ReferenceEquals(a, b) || (a != null && b != null && a.Forms.Count == b.Forms.Count && a.Forms.All(f => b.Forms.GetValueOrDefault(f.Key) == f.Value));

    /// <summary>Thai, Lao, Burmese and Khmer have no spaces between words, and the app cannot find the words.</summary>
    private static bool HasLongRun(string text)
    {
        var run = 0;
        foreach (var c in text)
        {
            run = c is (>= '\u0E00' and <= '\u0EFF') or (>= '\u1000' and <= '\u109F') or (>= '\u1780' and <= '\u17FF') ? run + 1 : 0;
            if (run >= LongRun)
            {
                return true;
            }
        }

        return false;
    }
}
