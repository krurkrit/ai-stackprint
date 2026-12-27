// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>One language of <see cref="LanguageList"/>: a file in <c>languages/</c> of this project's repository.</summary>
/// <param name="File">Its name, <c>th.json</c> or <c>th.formal.json</c>; checked, since it becomes a path and an address.</param>
/// <param name="Authors">Who translated it, as they want to be credited.</param>
/// <param name="Date">The day of the commit that last changed it.</param>
/// <param name="Commit">That commit: the file is asked for as it was there.</param>
/// <param name="Sha256">Of the file's bytes.</param>
public sealed record LanguageEntry(string File, string Locale, string Name, string EnglishName, IReadOnlyList<string> Authors, int Size, DateOnly Date, string Commit, string Sha256)
{
    /// <summary>The value of the <c>language</c> setting: the file's name without its ending.</summary>
    public string Id => Path.GetFileNameWithoutExtension(File);
}
