// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Text.Json.Serialization;

namespace AiStackprint.Services;

/// <summary>
/// A change AI Stackprint made, recorded in its backup folder (<see cref="ChangeBackups.Manifest"/>, beside the copies): each path it wrote with a copy of what
/// was there before and a stamp of what it wrote, so <see cref="ChangeBackups.Restore"/> can put it back. A change made by a tool's own command, or files moved to
/// the Recycle Bin, has no entries. Paths, times and stamps only, never contents; never exported.
/// </summary>
/// <param name="When">When it was made (local time).</param>
/// <param name="Apps">The app (or apps) whose files changed, as shown ("Codex CLI").</param>
/// <param name="Item">What changed ("code-review", "settings.json").</param>
/// <param name="What">How, as shown ("Skill · 2 changed, 1 added").</param>
public sealed record ChangeRecord(DateTime When, string Apps, string Item, string What, IReadOnlyList<ChangeEntry> Entries)
{
    /// <summary>A <see cref="ChangeKind"/>; records Agents sync wrote before History have none.</summary>
    public string Kind { get; init; } = ChangeKind.Sync;

    /// <summary>The command that made the change, for a tool's own command (a plugin or app update, git pull).</summary>
    public IReadOnlyList<string>? Command { get; init; }

    /// <summary>When it was put back; a change is restored once.</summary>
    public DateTime? Restored { get; init; }

    /// <summary>The backup folder (not saved: it is where the record was read).</summary>
    [JsonIgnore]
    public string Folder { get; init; } = "";
}
