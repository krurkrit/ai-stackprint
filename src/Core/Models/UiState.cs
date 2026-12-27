// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Text.Json.Serialization;
using AiStackprint.Services;

namespace AiStackprint.Models;

public class UiState
{
    public DateTime? UpdateCheckedUtc { get; set; }     // last successful update check
    public string? UpdateDismissed { get; set; }        // "Later" on this version: no notice until a newer one
    public string? LastRunVersion { get; set; }         // the version that ran last: a higher one now means the app was updated (What's new)
    public string? SkippedVersion { get; set; }         // the version you went back from: Update automatically and the notice leave it out; Check now still offers it
    public string? WentBackFrom { get; set; }           // set when a go back was downloaded: the card "went back to x" shows once on the next start of the older version
    public string? JustUpdatedFrom { get; set; }        // set on the first start after an update, cleared on the next start: a crash notice in between offers Go back
    public StoredNotes? WhatsNew { get; set; }          // notes of the newest release the update check found, for the card after an update
    public string? WhatsNewShown { get; set; }          // the version whose What's new card was shown (once per version)
    public DateTime? ModelDataCheckedUtc { get; set; }  // last model data check, whatever its result
    public string? ModelDataEtag { get; set; }          // GitHub's ETag of the copy in cache/models.json (If-None-Match)
    [JsonConverter(typeof(KeptPhraseJson))]
    public Phrase? ModelDataResult { get; set; }        // what the last check found, as shown in Settings
    public DateTime? LanguagesCheckedUtc { get; set; }  // last time the list of languages was asked for, whatever its result
    public string? LanguagesEtag { get; set; }          // GitHub's ETag of the copy in cache/languages.json (If-None-Match)
    public string? BenchmarkKey { get; set; }           // your Artificial Analysis API key: machine-only (state.json is never exported), never shown or logged
    public DateTime? BenchmarkCheckedUtc { get; set; }  // last benchmark download, whatever its result
    [JsonConverter(typeof(KeptPhraseJson))]
    public Phrase? BenchmarkResult { get; set; }        // what it found, as shown in Settings
    public List<string> ComparedModels { get; set; } = [];   // models in the Compare tab's slots of the Models page, in slot order
    public List<Bookmark> Bookmarks { get; set; } = [];     // steps starred or noted in the log viewer: machine-only, never exported
    public List<string>? ValueRuns { get; set; }            // runs picked on the Value chart of the Models page; null: the best run of each model
    public string ModelsTab { get; set; } = "Catalog";      // the tab the Models page was left on: Catalog, Compare or Value
    public string AppearanceTab { get; set; } = "General";  // the tab Settings › Appearance was left on: General or Colors (a change there rebuilds the page on it)
    public string ProjectTab { get; set; } = "Overview";    // the tab a project page was left on: a name in ProjectView.Build (every project opens on it)
    public int UseDays { get; set; } = 30;                  // the period of the use counts (Usage tabs): 90, 30 or 7 days
    public bool HookTime { get; set; }                     // the Hooks page's chart shows how long hooks took, not how often they ran
    public List<string> UseTabs { get; set; } = [];         // item kinds whose page was left on its Usage tab; "Mcp" and "Hooks" are those pages
    public WidgetPlace? WidgetPosition { get; set; }        // where the usage widget was left, and the screen it was on
    public MainPlace? MainPosition { get; set; }             // where the main window was left: place, size, maximized or full screen
    public Dictionary<string, DateTime> AlertsSent { get; set; } = [];   // alert key → when it was sent (UTC): each alert fires at most once
    public List<string> AccountsDeclined { get; set; } = [];  // folders that look like a second account, answered with "Not now": not offered again
    public DateTime? AlertsPausedUntil { get; set; }        // "Pause alerts for 1 hour" (UTC)
}
