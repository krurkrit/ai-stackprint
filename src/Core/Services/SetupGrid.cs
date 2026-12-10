// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>How one app stands in a <see cref="SetupRow"/>.</summary>
public enum SyncCell { Same, Differs, Missing, NotSupported }

/// <summary>The row's state: any app differs, else any lacks it, else all the same.</summary>
public enum SyncStatus { Same, Missing, Differs }

/// <param name="Path">The file or folder it is in; null when missing or not supported.</param>
/// <param name="Fingerprint">SHA-256 of its content (a hash only; nothing else is kept).</param>
/// <param name="Text">For a server: its command or address, secrets hidden.</param>
/// <param name="Version">Which of the row's <see cref="SetupRow.Versions"/> this copy is; -1 when missing.</param>
public sealed record SetupEntry(SyncCell State, string? Path = null, string? Fingerprint = null, string? Text = null, int Version = -1);

/// <summary>One distinct copy of an item and the apps that hold it. <see cref="Path"/> is the file or folder of the first of them.</summary>
public sealed record SetupVersion(string Fingerprint, IReadOnlyList<string> Apps, string Path, string? Text, DateTime Edited);

/// <param name="Kind">Instructions, Skills or MCP servers.</param>
/// <param name="Versions">The distinct copies, the most common first (the newest first when they are as common): A, B, C.</param>
/// <param name="Reference">The app the others were compared with (version A); null: the most common copy.</param>
public sealed record SetupRow(string Kind, string Name, IReadOnlyDictionary<string, SetupEntry> Cells, IReadOnlyList<SetupVersion> Versions, string? Reference = null)
{
    public SyncStatus Status => Versions.Count > 1 ? SyncStatus.Differs
        : Cells.Values.Any(c => c.State == SyncCell.Missing) ? SyncStatus.Missing : SyncStatus.Same;
}

/// <param name="Apps">The columns of each kind: installed apps that can have that kind at this level.</param>
public sealed record SetupGrid(IReadOnlyDictionary<string, IReadOnlyList<string>> Apps, IReadOnlyList<SetupRow> Rows)
{
    public int Count(SyncStatus s) => Rows.Count(r => r.Status == s);
}
