// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Models;

/// <summary>A skills folder. Layout: "skill-folders" (…/name/SKILL.md) or "flat-md" (*.md files). Project and Local paths are relative to a project folder.</summary>
public class SkillSource
{
    public string Path { get; set; } = "";
    public string Level { get; set; } = "User";      // Project | Local | User | System
    public string Layout { get; set; } = "skill-folders";
    public int Depth { get; set; } = 4;
    public string? Os { get; set; }                  // windows | macos | linux; null = all
    public string? Label { get; set; }               // the app's own word for this level
    public bool Nested { get; set; }                 // Project folders: also look in sub-folders (monorepos)
    public bool Bundled { get; set; }                // skills here ship with the app; read-only
}
