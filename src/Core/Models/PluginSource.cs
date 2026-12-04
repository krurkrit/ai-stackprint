// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Models;

/// <summary>
/// Where an app keeps installed plugins or extensions, and how to read them (an <c>IPluginReader</c> format: codex, folders, vscode,
/// opencode-files, opencode-config, goose, enabled-list). A Project-level path is relative to each project folder.
/// </summary>
public class PluginSource
{
    public string Format { get; set; } = "folders";
    public string Path { get; set; } = "";
    public string Level { get; set; } = "User";              // User | System | Project
    public string? Os { get; set; }                          // windows | macos | linux; null = all
    public string? Label { get; set; }                       // the app's own word: Extension, Plugin
    public List<string> Manifests { get; set; } = [];        // folders: manifest files to look for, first found wins (default: PluginManifests.Known)
    public int Depth { get; set; } = 2;                      // folders: how deep plugin folders sit under Path
}
