// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Text.Json.Serialization;

namespace AiStackprint.Services;

/// <summary>A backup Agents sync made before it wrote: <c>sync.json</c> in its <c>backups/sync-…</c> folder, beside the copies.</summary>
/// <param name="When">When it was written (local time).</param>
/// <param name="Apps">The apps whose copy was written, as shown ("Codex CLI").</param>
/// <param name="Item">The skill or instruction file ("code-review", "Global instructions").</param>
/// <param name="What">What was written, as shown ("Skill · 2 changed, 1 added").</param>
public sealed record SyncBackup(DateTime When, string Apps, string Item, string What, IReadOnlyList<SyncBackupEntry> Entries)
{
    /// <summary>When it was put back; a backup is restored once.</summary>
    public DateTime? Restored { get; init; }

    /// <summary>The backup folder (not saved: it is where the manifest was read).</summary>
    [JsonIgnore]
    public string Folder { get; init; } = "";
}
