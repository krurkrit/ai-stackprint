// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Text.Json.Serialization;

namespace AiStackprint.Models;

/// <summary>One row in the inventory: an app, a plugin, a skill or a config file (Kind "Config").</summary>
public record Item(string Kind, string Name, string Description, string Source, string Level, string Path)
{
    public string App { get; init; } = "";        // AppDefinition.Id that produced the row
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

public record AppInfo(string Id, string Name, string Category, string? Logo, bool Installed, string? Folder);

public record ScanResult(List<Item> Items, List<AppInfo> Apps);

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

/// <summary>Where an app writes logs: a file, or a folder searched for <see cref="Pattern"/> up to <see cref="Depth"/> levels down.</summary>
public class LogSource
{
    public string Path { get; set; } = "";
    public string Pattern { get; set; } = "*.log";
    public int Depth { get; set; }
    public string Label { get; set; } = "Logs";        // e.g. Logs, Sessions, MCP
    public string Level { get; set; } = "User";        // Project paths are relative to a project folder
    public string? Os { get; set; }
    public string? Format { get; set; }                // parser for the Conversation view (claude-session, codex-session)
    public string? Account { get; set; }               // names whose logs these are when several accounts use the app (Usage card gets a filter)
}

public record LogFile(string App, string Label, string Path, long Size, DateTime Modified, string? Project, string? Format = null, string? Account = null);

/// <summary>Argument lists for the app's own plugin CLI. Tokens: {plugin}, {scope}. Run without a shell.</summary>
/// <summary>How an app is checked for a newer version: its npm package, where a native install keeps its versions, and the command that updates it.</summary>
public class AppUpdate
{
    public string? Npm { get; set; }                           // npm package name: the latest version comes from registry.npmjs.org; the installed one from the global package
    public string? Versions { get; set; }                      // folder with one entry per installed version (a native install); the newest name is the installed version
    public List<string> Command { get; set; } = [];            // the app's own update command (argv, run without a shell); empty: npm install -g <package>@latest, for a global npm package only
}

public class PluginCommands
{
    public List<string> Install { get; set; } = [];
    public List<string> Remove { get; set; } = [];
    public List<string> Update { get; set; } = [];   // {plugin}: the plugin's own update command
}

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

public enum AppOrigin { BuiltIn, Custom }

/// <summary>Data-driven description of an AI app. Built-ins live in default/apps.json; custom apps in the user's apps.json.</summary>
public class AppDefinition
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string Category { get; set; } = "agent";  // agent | orchestrator | editor | chat | runtime | shared | custom
    public string? Logo { get; set; }                         // key in Assets/logos.json; null = category icon
    public List<string> Detect { get; set; } = [];        // any existing folder => installed
    public List<SkillSource> Skills { get; set; } = [];       // skills folders; Project and Local paths are relative to a project folder
    public List<ConfigFile> Configs { get; set; } = [];
    public List<PartSource> Commands { get; set; } = [];     // command (saved prompt) folders
    public List<PartSource> Agents { get; set; } = [];       // agent (sub-agent) folders
    public string? PluginFormat { get; set; }                 // key of an IPluginReader
    public string? PluginManifest { get; set; }
    public PluginCommands? PluginCommands { get; set; }
    public List<PluginSource> Plugins { get; set; } = [];   // more plugin and extension locations, read the same way for every app
    public List<LogSource> Logs { get; set; } = [];
    public List<LogSource> Usage { get; set; } = [];       // usage-only sources (an app's database): Usage card, not the Logs page
    public string? Context { get; set; }                       // IContextRule id: what the app loads into context in a project (claude, codex, gemini, copilot, cursor)
    public string? Limits { get; set; }                        // ILimitProvider id: live plan and usage limits from the app's saved sign-in
    public AppUpdate? Update { get; set; }                     // how to check the app for a newer version and update it (npm package, versions folder, command)
    public string? Notes { get; set; }
    [JsonIgnore] public AppOrigin Origin { get; set; }
}

/// <summary>What the app remembers on this machine (state.json): not a preference, never exported.</summary>
/// <summary>A step of a log file you starred or wrote a note on (the file and the step's line in it).</summary>
public class Bookmark
{
    public string File { get; set; } = "";
    public long Line { get; set; }
    public bool Starred { get; set; }
    public string? Note { get; set; }
    public string Preview { get; set; } = "";   // the step's text on one line, to find it in the list
    public DateTime Saved { get; set; }
}

public class UiState
{
    public double PanelHeight { get; set; } = 340;      // bottom detail panel on the Skills, Plugins and project pages
    public DateTime? UpdateCheckedUtc { get; set; }     // last successful update check
    public string? UpdateDismissed { get; set; }        // "Later" on this version: no notice until a newer one
    public DateTime? ModelDataCheckedUtc { get; set; }  // last model data check, whatever its result
    public string? ModelDataEtag { get; set; }          // GitHub's ETag of the copy in cache/models.json (If-None-Match)
    public string? ModelDataResult { get; set; }        // what the last check found, as shown in Settings
    public string? BenchmarkKey { get; set; }           // your Artificial Analysis API key: machine-only (state.json is never exported), never shown or logged
    public DateTime? BenchmarkCheckedUtc { get; set; }  // last benchmark download, whatever its result
    public string? BenchmarkResult { get; set; }        // what it found, as shown in Settings
    public List<string> ComparedModels { get; set; } = [];   // models in the Compare tab's slots of the Models page, in slot order
    public List<Bookmark> Bookmarks { get; set; } = [];     // steps starred or noted in the log viewer: machine-only, never exported
    public string ModelsTab { get; set; } = "Catalog";      // the tab the Models page was left on: Catalog, Compare or Value
    public WidgetPlace? WidgetPosition { get; set; }        // where the usage widget was left, and the screen it was on
    public Dictionary<string, DateTime> AlertsSent { get; set; } = [];   // alert key → when it was sent (UTC): each alert fires at most once
    public DateTime? AlertsPausedUntil { get; set; }        // "Pause alerts for 1 hour" (UTC)
}

/// <summary>
/// Where the usage widget was left (<see cref="Services.WidgetPlacement"/>): on each axis the side of the work area it is near (Start, Center or End)
/// and its gap from that side, in device-independent units, so it keeps that gap after a resolution, scaling or taskbar change. The screen's
/// work area is in pixels, to find the same screen again.
/// </summary>
public class WidgetPlace
{
    public string AnchorX { get; set; } = "End";
    public string AnchorY { get; set; } = "End";
    public double OffsetX { get; set; }
    public double OffsetY { get; set; }
    public int ScreenX { get; set; }
    public int ScreenY { get; set; }
    public int ScreenWidth { get; set; }
    public int ScreenHeight { get; set; }
}

public class AppState
{
    public List<AppDefinition> Defs { get; set; } = [];
    public Settings Settings { get; set; } = Services.SettingsStore.Defaults();
    public UiState State { get; set; } = new();
    public List<string> Projects { get; } = [];                                    // in the order added; saved in projects.json
    public Dictionary<string, DateTime> ProjectAdded { get; } = [];              // when each was added (UTC), kept when one is relocated
    public List<Item> Items { get; set; } = [];
    public List<AppInfo> Apps { get; set; } = [];
    public Services.ScanChanges Changes { get; set; } = new([], null);   // since the scan before this one (saved between runs)
    public bool Checking { get; set; }                                         // the start shows the last run's scan (ScanSnapshot) while a scan checks it: Changes is not known yet
    public List<Services.HealthIssue> Health { get; set; } = [];                 // checks of the last scan, except the projects' (they follow the scan: see ProjectHealth)
    public List<Services.HealthIssue>? ProjectHealth { get; set; }               // the projects' checks of the last scan; null until they are done (they run after the dashboard shows)
    public bool HealthReady => ProjectHealth != null;
    public IEnumerable<Services.HealthIssue> AllHealth => ProjectHealth == null ? Health : Health.Concat(ProjectHealth);
    public List<Services.McpServer> Mcp { get; set; } = [];                      // MCP and LSP servers in the config files and plugins of the last scan
    public Services.UpdateReport Updates { get; set; } = Services.UpdateReport.Empty;   // what the last update check found (cache/updates.json); empty while the check is off
    public Dictionary<string, string> UpdatingApps { get; } = [];                // app id → the version being installed, while its update runs (the Apps page shows a spinner)
    public List<Services.Hook> Hooks { get; set; } = [];                         // hooks in the settings and hook files and plugins of the last scan
    public List<Services.Permission> Permissions { get; set; } = [];             // modes, allow / ask / deny rules, sandbox settings and guarding hooks of the last scan

    public List<AppDefinition> ShadowedApps { get; set; } = [];                  // your apps.json entries for tools that are now built in (not used)

    public AppDefinition? Def(string id) => Defs.FirstOrDefault(d => d.Id == id);

    public void Use(Services.Catalog c)
    {
        Defs = c.Defs;
        ShadowedApps = c.Shadowed;
    }
}
