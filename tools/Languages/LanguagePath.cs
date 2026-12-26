// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Text.RegularExpressions;

namespace AiStackprint.Languages;

/// <summary>Where a language is: <c>languages/th.json</c>, or <c>languages/th.formal.json</c> for a second wording.</summary>
internal static partial class LanguagePath
{
    public const string Folder = "languages/", Index = Folder + "index.json";

    /// <summary>The locale a file's name says, or null when it is not the name of a language file.</summary>
    public static string? Locale(string path) => Name().Match(path) is { Success: true } m ? m.Groups[1].Value : null;

    [GeneratedRegex("^languages/([a-z]{2,3}(?:-[A-Z][a-z]{3})?(?:-(?:[A-Z]{2}|[0-9]{3}))?)(?:\\.[a-z][a-z0-9-]{0,19})?\\.json\\z")]
    private static partial Regex Name();
}
