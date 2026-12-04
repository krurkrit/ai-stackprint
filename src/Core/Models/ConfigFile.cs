// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Models;

/// <summary>An instructions, settings or MCP file (or folder) the app reads. Project paths are relative to a project folder.</summary>
public class ConfigFile
{
    public string Path { get; set; } = "";
    public string Level { get; set; } = "User";
    public string Kind { get; set; } = "instructions"; // instructions | settings | mcp | ignore
    public string? Os { get; set; }
    public string? Label { get; set; }
    public bool Nested { get; set; }                   // Project files: also look in sub-folders
    public bool AppWritten { get; set; }               // the app rewrites it on its own (state, counters): edits are not listed as changes
}
