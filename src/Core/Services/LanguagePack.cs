// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>A language of this project, as Settings › Language lists it (<see cref="LanguagePacks.List"/>): offered on GitHub, downloaded, or both.</summary>
/// <param name="Id">The value of the <c>language</c> setting (<c>th</c>, <c>th.formal</c>).</param>
/// <param name="Usable">Texts that show; the others show in English.</param>
/// <param name="Offered">Its entry in the list; null when it was taken back since it was downloaded.</param>
/// <param name="Path">The downloaded file; null when it is not on this computer.</param>
/// <param name="Error">Why the downloaded file cannot be read.</param>
/// <param name="Newer">GitHub has another version than the one here.</param>
public sealed record LanguagePack(string Id, string Name, string EnglishName, int Usable, LanguageEntry? Offered, string? Path, Phrase? Error, bool Newer)
{
    /// <summary>It is on this computer and can be picked.</summary>
    public bool Ready => Path != null && Error == null;
}
