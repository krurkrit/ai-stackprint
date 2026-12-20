// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;

namespace AiStackprint.Services;

/// <summary>When the card "AI Stackprint updated to …" shows: once, on the first start after an update of an installed release build.</summary>
public static class WhatsNew
{
    /// <summary>
    /// True when this start follows an update: the switch is on, an earlier start is known (not a first install), this is a release build (no "-alpha"
    /// from a development checkout, which changes with every commit), the version went up, the notes kept from the check are this version's,
    /// and the card was not shown for it yet.
    /// </summary>
    public static bool Due(string? lastRun, string current, StoredNotes? notes, string? shownFor, bool enabled) =>
        enabled
        && !current.Contains('-', StringComparison.Ordinal)
        && UpdateCheck.ParseTag(lastRun) is { } before
        && UpdateCheck.ParseTag(current) is { } now
        && now > before
        && notes?.Version == current
        && shownFor != current;

    /// <summary>The notes to keep from a check: only a release newer than this build with some text; at most 20 000 characters.</summary>
    public static StoredNotes? Keep(UpdateCheck.Release? newer) =>
        newer?.Notes is { Length: > 0 } n ? new StoredNotes { Version = newer.Version.ToString(), Markdown = n.Length > 20_000 ? n[..20_000] : n } : null;
}
