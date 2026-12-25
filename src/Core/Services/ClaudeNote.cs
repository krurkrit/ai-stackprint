// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>One file of Claude Code's memory about a project.</summary>
/// <param name="Description">From its front matter; empty when it has none.</param>
/// <param name="Type">user, feedback, project or reference, from its front matter; empty for the index.</param>
public sealed record ClaudeNote(string Path, string Description, string Type, int Lines, DateTime Modified)
{
    public string Name => System.IO.Path.GetFileName(Path);

    /// <summary>MEMORY.md: loaded at each start; the other files only when Claude reads them.</summary>
    public bool Index => Name.Equals(ClaudeMemory.IndexName, StringComparison.OrdinalIgnoreCase);
}
