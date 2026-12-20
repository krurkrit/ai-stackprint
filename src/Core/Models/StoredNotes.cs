// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Models;

/// <summary>The notes of the newest release the update check found, kept in state.json so the card after an update can show them. Machine-only, never exported.</summary>
public sealed class StoredNotes
{
    public string Version { get; set; } = "";
    public string Markdown { get; set; } = "";
}
