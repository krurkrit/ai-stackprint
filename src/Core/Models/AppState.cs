// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Models;

public class AppState
{
    public List<AppDefinition> Defs { get; set; } = [];
    public Settings Settings { get; set; } = Services.SettingsStore.Defaults();
    public UiState State { get; set; } = new();
    public List<string> Projects { get; } = [];                                    // in the order added; saved in projects.json (shown A to Z: Ctx.ByName)
    public Dictionary<string, DateTime> ProjectAdded { get; } = [];              // when each was added (UTC), kept when one is relocated
    public Dictionary<string, List<string>> ProjectApps { get; } = [];           // the AI apps each project uses (app ids); none: Settings.ProjectApps (see Services.ProjectApps)
    public List<Item> Items { get; set; } = [];
    public TagSet Tags { get; set; } = new();                                  // your own tags (tags.json): Services.Tags
    public List<AppInfo> Apps { get; set; } = [];
    public Services.ScanChanges Changes { get; set; } = new([], null);   // since the scan before this one (saved between runs)
    public bool Checking { get; set; }                                         // the start shows the last run's scan (ScanSnapshot) while a scan checks it: Changes is not known yet
    public List<(AppDefinition App, string Folder)> FoundAccounts { get; set; } = [];   // folders that look like another account of an app, found with the last scan: offered on the Dashboard
    public List<Services.HealthIssue> Health { get; set; } = [];                 // checks of the last scan, except the projects' (they follow the scan: see ProjectHealth)
    public List<Services.HealthIssue>? ProjectHealth { get; set; }               // the projects' checks of the last scan; null until they are done (they run after the dashboard shows)
    public bool HealthReady => ProjectHealth != null;
    public List<Services.ContextUse> ContextUses { get; set; } = [];          // how full each project's instruction files make each limit, for the apps it uses (with ProjectHealth)
    public HashSet<string> ContextProjects { get; } = [];                     // the projects ContextUses was worked out for in this run; not saved with ProjectHealth
    public IEnumerable<Services.HealthIssue> AllHealth => ProjectHealth == null ? Health : Health.Concat(ProjectHealth);
    public List<Services.McpServer> Mcp { get; set; } = [];                      // MCP and LSP servers in the config files and plugins of the last scan
    public Services.UpdateReport Updates { get; set; } = Services.UpdateReport.Empty;   // what the last update check found (cache/updates.json); empty while the check is off
    public bool CheckingUpdates { get; set; }                                  // an update check runs: the Dashboard's Updates card shows a spinner, Check now waits
    public Dictionary<string, string> UpdatingApps { get; } = [];                // app id → the version being installed, while its update runs (the Apps page shows a spinner)
    public LanguageState Languages { get; } = new();                          // downloads and checks of Settings › Language, and the languages with an update
    public List<Services.Hook> Hooks { get; set; } = [];                         // hooks in the settings and hook files and plugins of the last scan
    public List<Services.Permission> Permissions { get; set; } = [];             // modes, allow / ask / deny rules, sandbox settings and guarding hooks of the last scan

    public List<AppDefinition> ShadowedApps { get; set; } = [];                  // your apps.json entries for tools that are now built in (not used)

    public AppDefinition? Def(string id) => Defs.FirstOrDefault(d => d.Id == id) ?? LimitDefs.FirstOrDefault(d => d.Id == id);

    /// <summary>What can show limits: the apps that have a provider, then the accounts you added.</summary>
    public IEnumerable<AppDefinition> LimitDefs => Defs.Where(d => d.Limits != null).Concat(Accounts);

    /// <summary>The accounts you added, each as an app of its own with what its folder holds.</summary>
    public IEnumerable<AppDefinition> Accounts => Services.LimitAccounts.Definitions(Defs, Settings);

    public void Use(Services.Catalog c)
    {
        Defs = c.Defs;
        ShadowedApps = c.Shadowed;
    }
}
