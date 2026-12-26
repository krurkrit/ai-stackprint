// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>What a language file has for this app, shown before it is added.</summary>
/// <param name="Usable">Texts that show.</param>
/// <param name="Unknown">Texts this app has no place for; they are left out.</param>
/// <param name="Problems">Texts that cannot be used, so English shows.</param>
/// <param name="Safety">Ids of its texts that ask before something is sent, changed or deleted and say something else than the English.</param>
public sealed record LanguageReview(int Usable, int Unknown, IReadOnlyList<LanguageProblem> Problems, IReadOnlyList<string> Safety)
{
    public static LanguageReview Of(LanguageFile file)
    {
        var english = EnglishTexts.All;
        var known = file.Strings.Where(s => english.ContainsKey(s.Key)).ToList();
        var problems = LanguageChecks.Run(file, english).Where(p => english.ContainsKey(p.Id)).ToList();
        var broken = problems.Select(p => p.Id).ToHashSet(StringComparer.Ordinal);
        return new(known.Count - problems.Count, file.Strings.Count - known.Count, problems,
            [.. known.Where(s => english[s.Key].Safety && !broken.Contains(s.Key) && !s.Value.Forms.Values.SequenceEqual(english[s.Key].Text.Forms.Values)).Select(s => s.Key)]);
    }
}
