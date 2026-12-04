// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>A match: 1-based line number in the file, the line text (trimmed for display), and the match position within the full line.</summary>
public record SearchHit(long Line, string Text, int Column, int Length)
{
    /// <summary>The file the line is in when it is not the file that was searched: a sub-agent's own file (Claude Code); null = the searched file itself.</summary>
    public string? Source { get; init; }

    /// <summary>What a step result shows above its text: its time, who and tool; null for a result that is a plain line of a file.</summary>
    public string? Caption { get; init; }
}
