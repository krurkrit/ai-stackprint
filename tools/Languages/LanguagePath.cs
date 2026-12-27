// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

namespace AiStackprint.Languages;

/// <summary>Where a language is: <c>languages/th.json</c>, or <c>languages/th.formal.json</c> for a second wording.</summary>
internal static class LanguagePath
{
    public const string Folder = "languages/", Index = Folder + "index.json";

    /// <summary>The locale a file's name says, or null when it is not the name of a language file.</summary>
    public static string? Locale(string path) => path.StartsWith(Folder, StringComparison.Ordinal) ? LanguageList.LocaleOf(path[Folder.Length..]) : null;
}
