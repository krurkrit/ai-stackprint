// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using AiStackprint.Services;

using Avalonia.Controls;

namespace AiStackprint.Ui;

/// <summary>What every view needs: state, navigation, rescan and the owner window for dialogs.</summary>
internal class Ctx(AppState s, Window owner, Action<string> go, Action rescan)
{
    public AppState S { get; } = s;
    public Window Owner { get; } = owner;
    public void Go(string view) => go(view);
    public void Rescan() => rescan();
    public bool SettingsChanged { get; set; }
    public Action AddApp { get; init; } = () => { };
    public Action AddProject { get; init; } = () => { };
    /// <summary>Offers the folders AI apps ran in that are not in the project list.</summary>
    public Action FindProjects { get; init; } = () => { };
    /// <summary>Asks which AI apps work in a project (its folder) and shows its page again with them.</summary>
    public Action<string> ChooseProjectApps { get; init; } = _ => { };
    /// <summary>Re-applies Appearance settings and rebuilds the UI.</summary>
    public Action Restyle { get; init; } = () => { };
    /// <summary>Shows the language the settings name, everywhere and at once. True while the texts of that language are being typed: the page stays as it is.</summary>
    public Action<bool> Relanguage { get; init; } = _ => { };
    /// <summary>Reads settings, projects and apps from their files again and rescans (after an import).</summary>
    public Action Reload { get; init; } = () => { };
    /// <summary>Rebuilds the current page from the last scan (no rescan).</summary>
    public Action Refresh { get; init; } = () => { };
    /// <summary>Opens a skill or plugin on its page with the detail panel showing it.</summary>
    public Action<Item> Open { get; init; } = _ => { };
    /// <summary>Opens the Skills or Plugins page filtered to an app and/or a search text.</summary>
    public Action<string, string?, string?> Browse { get; init; } = (_, _, _) => { };
    /// <summary>Opens a kind's page with its Level menu showing only one level (kind, level).</summary>
    public Action<string, string> BrowseLevel { get; init; } = (_, _) => { };
    /// <summary>Opens the Apps, Plugins or Skills page showing only what has a newer version (kind: App, Plugin or Skill).</summary>
    public Action<string> BrowseUpdates { get; init; } = _ => { };
    /// <summary>Opens History showing only one kind of change (a <c>ChangeKind</c>).</summary>
    public Action<string> BrowseHistory { get; init; } = _ => { };
    /// <summary>Opens the Permissions page on its Keys and sign-in tab.</summary>
    public Action ShowKeys { get; init; } = () => { };
    /// <summary>Opens Models on its Providers tab.</summary>
    public Action ShowProviders { get; init; } = () => { };
    /// <summary>Reads where apps send requests (Providers); tests pass one with a made-up environment and home.</summary>
    public Func<RouteScan> Routes { get; init; } = RouteScan.ForThisComputer;
    /// <summary>Reads Keys and sign-in; tests pass one with a made-up environment and home.</summary>
    public Func<KeyScan> Keys { get; init; } = KeyScan.ForThisComputer;
    /// <summary>Draws the Dashboard's Updates card again, alone, when the Dashboard shows; false when it does not (the caller redraws its own page).</summary>
    public Func<bool> RedrawUpdates { get; init; } = () => false;
    /// <summary>A language download or check started or ended: draws the marks and, when it shows, Settings › Language again.</summary>
    public Action LanguagesChanged { get; init; } = () => { };
    /// <summary>Opens a session of an app (its log file) in the log viewer on the Logs page.</summary>
    public Action<string, string> OpenSession { get; init; } = (_, _) => { };
    /// <summary>Esc on the current page (closes an open panel); returns true when handled. Reset on every page change.</summary>
    public Func<bool>? Escape { get; set; }

    /// <summary>The key of the item whose page shows (<see cref="ItemBrowser.Key"/>); null on a list.</summary>
    public string? Item { get; set; }
    /// <summary>Live usage limits, shared by the dashboard and app pages.</summary>
    public LimitsService Limits { get; init; } = null!;
    /// <summary>The counts of past days kept by the app, added to what the logs still hold (<see cref="UsageArchive"/>); null = the logs only.</summary>
    public UsageArchive? Archive { get; init; }
    /// <summary>What the session logs say was used, for the Usage tabs.</summary>
    public UseLogs Uses => field ??= new(this);
    /// <summary>The tests of MCP servers started on the Servers page, and what they found.</summary>
    public ServerTests Tests => field ??= new(this);
    /// <summary>The running app (tray, widget, alerts); null for a window of its own (tests).</summary>
    public AppHost? Host { get; init; }

    public AppInfo? Info(string appId) => S.Apps.FirstOrDefault(a => a.Id == appId);
    private List<Item>? _countsFor;
    private Dictionary<(string, string), int> _counts = [];
    /// <summary>Items per app and kind; counted once per scan, not once per call.</summary>
    public int Count(string appId, string kind)
    {
        if (!ReferenceEquals(_countsFor, S.Items))
        {
            _countsFor = S.Items;
            _counts = S.Items.GroupBy(i => (i.App, i.Kind)).ToDictionary(g => g.Key, g => g.Count());
        }
        return _counts.GetValueOrDefault((appId, kind));
    }

    /// <summary>Apps to show: scanned apps, minus not-installed ones when the setting is on.</summary>
    public IEnumerable<AppInfo> ShownApps => S.Apps.Where(a => a.Installed || !S.Settings.HideNotInstalled);

    /// <summary>The shown apps' definitions, then the accounts of these apps: whatever reads usage or logs.</summary>
    public List<AppDefinition> ShownDefs => LimitAccounts.With([.. S.Defs.Where(d => ShownApps.Any(a => a.Id == d.Id))], S.Settings);

    /// <summary>An app's name from its id (the id for an app no longer defined).</summary>
    public string AppName(string id) => S.Def(id)?.Name ?? id;

    public static string ProjectName(string path) => Path.GetFileName(path.TrimEnd('/', '\\'));

    /// <summary>Project folders as the user sees them listed (side menu, Ctrl+K, a project to pick): A to Z by name, case ignored, then by path.
    /// The saved list keeps the order they were added.</summary>
    public static IEnumerable<string> ByName(IEnumerable<string> projects) =>
        projects.OrderBy(ProjectName, StringComparer.CurrentCultureIgnoreCase).ThenBy(p => p, StringComparer.OrdinalIgnoreCase);
}
