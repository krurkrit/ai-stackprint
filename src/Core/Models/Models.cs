// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Models;

/// <summary>One row in the inventory: an app, a plugin, a skill or a config file (Kind "Config").</summary>
public record Item(string Kind, string Name, string Description, string Source, string Level, string Path)
{
    public string App { get; init; } = "";        // AppDefinition.Id that produced the row
    public string? Account { get; init; }         // the name of the account whose folder it was found in (LimitAccounts); null: the app's own
    public string? Project { get; init; }         // project folder, for Project-level rows
    public string? Plugin { get; init; }          // plugin id when a skill ships inside a plugin
    public string? Scope { get; init; }           // raw plugin scope (user | project | local | managed)
    public bool Bundled { get; init; }            // ships with the app itself (e.g. Codex system skills)
    public string? LevelLabel { get; init; }      // the app's own word for the level (REPO, ADMIN, Workspace)
    public IReadOnlyList<string> Invokers { get; init; } = [];   // skills: who can start it, "Agent" and/or "User" (from SKILL.md front matter)
    public string? Version { get; init; }         // plugins: version from the app's plugin registry
    public string? Author { get; init; }          // plugin manifest author, or SKILL.md author / metadata.author
    public IReadOnlyList<string> Keywords { get; init; } = [];   // plugins: keywords from the manifest (search)
    public IReadOnlyList<string> Provides { get; init; } = [];   // plugins: what it adds, PluginParts keys (skills, commands, agents, hooks, mcp, lsp)
    public bool AppWritten { get; init; }        // config files the app rewrites on its own: edits are not listed as changes
}
