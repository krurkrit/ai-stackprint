// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Models;

/// <summary>
/// A folder of command or agent files, one file each (.claude/commands, .github/prompts, .gemini/commands …); an app lists them under
/// <c>commands</c> or <c>agents</c>. Project paths are relative to a project folder.
/// </summary>
public class PartSource
{
    public string Path { get; set; } = "";
    public string Level { get; set; } = "User";
    public string Pattern { get; set; } = "*.md";       // file name patterns, separated by ;
    public int Depth { get; set; } = 2;                 // sub-folders read below Path (their names prefix the command: team:review)
    public string? Os { get; set; }
    public string? Label { get; set; }                  // the app's own word (Prompts, Workflows, Droids)
}
