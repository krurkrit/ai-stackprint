// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>What one app's logs (and the archive) say was used in the period.</summary>
/// <param name="Uses">The uses, the day-was-counted rows left out.</param>
/// <param name="From">The first day from which every day was counted; null when nothing was.</param>
/// <param name="Kept">Days that come from the <see cref="UsageArchive"/>: the app deleted its logs of them.</param>
/// <param name="Estimate">The app does not log a use as such: it is worked out (a skill from its opened file, a server from the script that calls it).</param>
public sealed record ItemUses(IReadOnlyList<ItemUse> Uses, DateOnly? From, IReadOnlySet<DateOnly> Kept, bool Estimate)
{
    /// <summary>The kinds of <see cref="ItemUse"/> the app's logs show; another kind is not known, never unused.</summary>
    public IReadOnlySet<string> Kinds { get; init; } = new HashSet<string>();
}
