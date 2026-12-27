// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Text.Json.Serialization;

namespace AiStackprint.Models;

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
    public string? SharedSkills { get; set; }                  // a User skills folder of Shared agents this app also reads: new skills go there
    public string? PluginFormat { get; set; }                 // key of an IPluginReader
    public string? PluginManifest { get; set; }
    public PluginCommands? PluginCommands { get; set; }
    public ServerCommands? ServerCommands { get; set; }      // the app's own command that removes an MCP server
    public List<PluginSource> Plugins { get; set; } = [];   // more plugin and extension locations, read the same way for every app
    public List<LogSource> Logs { get; set; } = [];
    public List<LogSource> Usage { get; set; } = [];       // usage-only sources (an app's database): Usage card, not the Logs page
    public string? Context { get; set; }                       // IContextRule id: what the app loads into context in a project (claude, codex, gemini, copilot, cursor)
    public string? Limits { get; set; }                        // ILimitProvider id: live plan and usage limits from the app's saved sign-in
    public AppUpdate? Update { get; set; }                     // how to check the app for a newer version and update it (npm package, versions folder, command)
    public string? Resume { get; set; }                        // command that continues a session in a terminal, {id} = its id: only copied, never run
    public List<KeySource> Keys { get; set; } = [];       // where the app takes credentials from (Keys and sign-in): never read for the value
    public List<RouteSource> Routes { get; set; } = [];   // settings that say where the app sends requests (Providers): a switch or a base URL (host only)
    public bool RunsModels { get; set; }                       // it runs models on this computer itself: its provider is Local
    public AppHome? Home { get; set; }                         // its folder, when the app can use another one for a second account
    public string? Notes { get; set; }
    [JsonIgnore] public AppOrigin Origin { get; set; }
    /// <summary>For another account of an app (<see cref="Services.LimitAccounts"/>): that app's id, the account's config folder and its name.</summary>
    [JsonIgnore] public string? AccountOf { get; set; }
    [JsonIgnore] public string? AccountFolder { get; set; }
    [JsonIgnore] public string? AccountName { get; set; }
}
