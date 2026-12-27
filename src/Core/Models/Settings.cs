// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Models;

/// <summary>
/// User preferences. The defaults and what each one means are in default/settings.json (built in), not here: get a default set from
/// <see cref="Services.SettingsStore.Defaults"/>, not with <c>new</c>. Keys this version does not know are kept (<see cref="Extra"/>).
/// </summary>
public class Settings
{
    [System.Text.Json.Serialization.JsonConstructor]
    internal Settings() { }

    public List<string> HiddenApps { get; set; } = [];
    public bool HideNotInstalled { get; set; }
    /// <summary>The AI apps a new project starts with (app ids); Add project folder asks, and each project keeps its own (<see cref="AppState.ProjectApps"/>).</summary>
    public List<string> ProjectApps { get; set; } = [];
    /// <summary>The language on screen: <c>en</c>, a downloaded one (<c>th</c>, <see cref="Services.LanguagePacks.Find"/>) or <c>yours/…</c> (<see cref="Services.OwnLanguages.Chosen"/>).</summary>
    public string Language { get; set; } = "";
    /// <summary>Read the list of languages once a day (<see cref="Services.LanguageUpdate"/>); an update is only shown.</summary>
    public bool CheckLanguages { get; set; }
    public string Theme { get; set; } = "";
    /// <summary>Font settings by key (<see cref="Services.FontRoles"/>): family, size and weight of each, and how they link to each other. Work with them through <see cref="Services.FontRuleSet"/>.</summary>
    public Dictionary<string, FontRule> Fonts { get; set; } = [];
    public bool LogLineNumbers { get; set; }
    public int FadeSeconds { get; set; }
    public bool Animations { get; set; }
    public int VirtualListRows { get; set; }
    public int LimitsRefreshMinutes { get; set; }
    public List<string> LimitsEnabled { get; set; } = [];
    /// <summary>More sign-ins of an app, each in its own folder (<see cref="Services.LimitAccounts"/>).</summary>
    public List<LimitAccount> LimitAccounts { get; set; } = [];
    /// <summary>Show the signed-in account's email on a limits card.</summary>
    public bool ShowAccount { get; set; }
    /// <summary>Ask providers' status pages for outages (<see cref="Services.ProviderStatus"/>).</summary>
    public bool CheckStatus { get; set; }
    /// <summary>Fetch the web images of previewed documents (<see cref="Services.WebImages"/>).</summary>
    public bool LoadWebImages { get; set; }
    /// <summary>Keep the counts of each day's usage (<see cref="Services.UsageArchive"/>).</summary>
    public bool UsageArchiveEnabled { get; set; }
    /// <summary>Days the archive keeps, 1 to 90 (anything else is 90).</summary>
    public int UsageArchiveDays { get; set; }
    public bool TrayEnabled { get; set; }
    public bool StartAtLogin { get; set; }
    public bool WidgetEnabled { get; set; }
    public bool WidgetOnTop { get; set; }
    public int WidgetOpacity { get; set; }
    /// <summary>The widget's theme: "App" (the same as the main window), "Light" or "Dark".</summary>
    public string WidgetTheme { get; set; } = "";
    /// <summary>The widget card's background and its text, as #RRGGBB; empty: the widget theme's own.</summary>
    public string WidgetBackground { get; set; } = "";
    public string WidgetText { get; set; } = "";
    public Dictionary<string, List<string>> WidgetShow { get; set; } = [];
    public bool AlertsEnabled { get; set; }
    /// <summary>When alerts may be sent (a rule's own <see cref="AlertRule.Hours"/> replace these for that rule).</summary>
    public AlertHours AlertHours { get; set; } = new();
    /// <summary>What sends an alert; the defaults are in default/settings.json. Checked by <see cref="Services.AlertRules"/>.</summary>
    public List<AlertRule> AlertRules { get; set; } = [];
    public bool CheckUpdates { get; set; }
    /// <summary>With <see cref="CheckUpdates"/>, a newer release is downloaded at once and installed on Restart or quit (<see cref="Services.UpdateCheck.Next"/>).</summary>
    public bool ShowWhatsNew { get; set; }
    public bool AutoUpdate { get; set; }
    public bool CheckItemUpdates { get; set; }
    public List<string> UpdateHosts { get; set; } = [];
    public bool BenchmarksEnabled { get; set; }
    public ThemeColors Light { get; set; } = new();
    public ThemeColors Dark { get; set; } = new();
    /// <summary>How charts get colors past the palette (<see cref="Services.PaletteGenerator"/>).</summary>
    public ChartColors ChartColors { get; set; } = new();

    /// <summary>Keys of a newer version (or ones this version dropped): read and written back unchanged.</summary>
    [System.Text.Json.Serialization.JsonExtensionData]
    public Dictionary<string, System.Text.Json.JsonElement>? Extra { get; set; }
}
