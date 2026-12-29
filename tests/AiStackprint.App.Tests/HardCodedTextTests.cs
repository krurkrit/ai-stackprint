// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Text.RegularExpressions;

using AiStackprint.Services;

using Xunit;

namespace AiStackprint.App.Tests;

/// <summary>
/// Texts on screen come from <c>default/strings.json</c> through <c>T.Get</c>. Pages move one at a time (docs/history/plan-languages.md, phase 3): add the file to <see cref="_moved"/>
/// when its texts are out, and it stays that way.
/// </summary>
public partial class HardCodedTextTests
{
    private static readonly string[] _moved =
    [
        "AppActions.cs", "AppCategories.cs", "Busy.cs", "Cols.cs", "DayBars.cs", "Dialogs.cs", "Dialogs.Chrome.cs",
        "LanguageSection.cs", "LanguageSection.Files.cs", "LanguageSection.Packs.cs", "LanguageEditor.cs", "LanguageEditor.Rows.cs", "Dialogs.Language.cs", "Dialogs.LanguageCopy.cs", "MainWindow.Language.cs", "AppHost.Language.cs",
        "FilterBar.cs", "FilterBar.Group.cs", "FilterMenu.cs", "HeaderHelp.cs", "HealthView.cs", "HealthView.Uses.cs", "HealthView.RemoveHook.cs", "HealthView.Unused.cs", "Dialogs.RemoveHook.cs", "Dialogs.ReviewUnused.cs", "HealthView.Fix.cs", "HooksView.cs", "HistoryView.cs", "HistoryView.Rows.cs", "HistoryDetails.cs", "ChangeRestore.cs", "ItemBrowser.cs", "ItemBrowser.Panel.cs", "ItemBrowser.Updates.cs", "ItemBrowser.Uses.cs", "ItemBrowser.UseColumns.cs", "UseCard.cs", "UseCells.cs", "UseLogs.cs", "UseTabs.cs", "UseTrend.cs", "McpView.Uses.cs", "HooksView.Uses.cs", "HooksView.Time.cs", "UseTimes.cs", "Dialogs.HookError.cs", "Dialogs.RemoveUnused.cs", "ItemDetail.cs", "ItemDetail.Files.cs", "ItemDetail.Pin.cs", "ItemDetail.Sections.cs", "ItemDetail.Tree.cs", "ItemDetail.Updates.cs", "ItemNames.cs", "LibraryView.cs", "McpView.cs", "Levels.cs", "PermissionsView.cs", "PermissionsView.Keys.cs", "Dialogs.HookEvents.cs", "PreviewList.cs",
        "ProjectField.cs", "ProjectsView.cs", "SearchHelp.cs", "SkillFilter.cs", "SourceCell.cs", "T.cs", "Table.cs",
        "Table.Build.cs", "TagUi.cs", "TimeText.cs", "Toast.cs", "UpdateView.Plugins.cs", "UpdateView.Skills.cs", "UpdateView.ToolSkills.cs", "Widgets.Cards.cs", "Widgets.Choices.cs",
        "Widgets.Filters.cs", "Widgets.cs", "Widgets.Hover.cs", "Widgets.Inputs.cs", "Widgets.Keys.cs", "Widgets.Stepper.cs",
        "AppsView.cs", "AppsView.Filters.cs", "AppsView.Providers.cs", "AppsView.Updates.cs", "AddAppDialog.Find.cs", "AddAppDialog.cs", "AppChecklist.cs", "AppDetailView.Accounts.cs", "AppDetailView.Configs.cs", "AppDetailView.Keys.cs", "AppDetailView.Provider.cs", "AppDetailView.Usage.cs", "AppDetailView.cs", "AccountsCard.cs", "KeysTable.cs", "HoldsCell.cs", "ConfigPanel.cs", "EffortSettingsCard.cs", "ProviderCards.cs",
        "ProjectView.Effort.cs", "ProjectView.Git.cs", "ProjectView.Limits.cs", "ProjectView.Lines.cs", "ProjectView.Memory.cs", "ProjectView.Plans.cs", "ProjectView.Sessions.cs", "ProjectView.Usage.cs", "ProjectView.cs", "ProjectAppsSection.cs", "ProjectChecksSection.cs", "Dialogs.ProjectApps.cs", "Dialogs.FindProjects.cs", "MainWindow.Projects.cs", "LiveSessionsCard.cs", "EffortCard.cs", "LinesCard.cs", "ReadingsCard.cs", "WorkHours.cs", "SessionDots.cs", "LogSummaryCard.cs", "ContextSection.Bar.cs", "ContextSection.Export.cs", "ContextSection.How.cs", "ContextSection.Matrix.cs", "ContextSection.Preview.cs", "ContextSection.Start.cs", "ContextSection.View.cs", "ContextSection.cs",
        "DashboardView.Categories.cs", "DashboardView.Loading.cs", "DashboardView.Plugins.cs", "DashboardView.Tiles.cs", "DashboardView.Toolkit.cs", "DashboardView.Updates.cs", "DashboardView.cs", "WeekCard.cs", "ServerTests.cs", "ServerTestCell.cs", "Dialogs.ServerTest.cs", "WeekCard.Lists.cs", "WeekCard.Projects.cs", "WeekColumns.cs", "WeekBars.cs", "AiFoldersSection.cs", "ClaudeSettingsSection.cs", "DotBurst.cs", "FlowChart.cs", "FlowChart.Paint.cs", "HookFlows.cs", "HookFlow.Parts.cs", "HookFlow.cs", "UpdateNames.cs",
        "SetupSyncView.Grid.cs", "SetupSyncView.cs", "SetupDiffView.Aligned.cs", "SetupDiffView.Arrows.cs", "SetupDiffView.Copy.cs", "SetupDiffView.Editors.cs", "SetupDiffView.Files.cs", "SetupDiffView.Panes.cs", "SetupDiffView.Pick.cs", "SetupDiffView.Replace.cs", "SetupDiffView.Save.cs", "SetupDiffView.cs",
        "UsageView.Heat.cs", "UsageView.Providers.cs", "UsageView.cs", "UsageCard.Chart.cs", "UsageCard.cs",
        "LimitNames.cs", "LimitsView.Accounts.cs", "LimitsView.AlertMe.cs", "LimitsView.Consent.cs", "LimitsView.Pace.cs", "LimitsView.Resets.cs", "LimitsView.SignIn.cs", "LimitsView.Today.cs", "LimitsView.Tray.cs", "LimitsView.cs", "PaceChart.Hover.cs", "PaceChart.Weekly.cs", "PaceChart.cs", "ResetChart.cs",
        "ModelNames.cs", "ModelsView.Benchmarks.cs", "ModelsView.Compare.cs", "ModelsView.Providers.cs", "ModelsView.Value.cs", "ModelsView.ValueTables.cs", "ModelsView.cs", "ValueChart.cs", "ValueChart.Paint.cs", "Dialogs.Model.cs", "Dialogs.ValueRuns.cs", "RadarChart.cs",
        "LogsView.Files.cs", "LogsView.Groups.cs", "LogsView.Sessions.cs", "LogsView.cs", "LogViewer.AllFiles.cs", "LogViewer.Bookmarks.cs", "LogViewer.Export.cs", "LogViewer.Follow.cs", "LogViewer.Lines.cs", "LogViewer.Load.cs", "LogViewer.Modes.cs", "LogViewer.Results.cs", "LogViewer.Search.cs", "LogViewer.SessionSearch.cs", "LogViewer.Window.cs", "LogViewer.cs", "ReadableLog.Bookmark.cs", "ReadableLog.Compact.cs", "ReadableLog.Content.cs", "ReadableLog.Copy.cs", "ReadableLog.Follow.cs", "ReadableLog.Graph.cs", "ReadableLog.Lines.cs", "ReadableLog.Result.cs", "ReadableLog.Summary.cs", "ReadableLog.Usage.cs", "ReadableLog.Window.cs", "ReadableLog.cs",
        "FontNames.cs", "FontSetting.cs", "SettingsView.cs", "AppearanceSection.cs", "AppearanceSection.Samples.cs", "ColorSettings.Samples.cs", "ColorSettings.Editor.cs", "ColorSettings.Choices.cs", "ColorSettings.cs", "ChartPaletteSettings.Codes.cs", "ChartPaletteSettings.cs", "ChartPaletteSettings.Preview.cs", "ChartPaletteSettings.Generator.cs",
        "AlertsSection.cs", "AlertHoursPick.cs", "RuleDialog.Conditions.cs", "RuleDialog.Events.cs", "RuleDialog.Preview.cs", "RuleDialog.cs",
        "NetworkSection.cs", "TagsSection.cs", "TransferSection.cs", "UsageArchiveSection.cs", "BenchmarksSection.cs", "CreditsSection.cs", "UpdateView.cs", "UpdateView.Auto.cs", "UpdateView.Back.cs", "UpdateView.Install.cs", "UpdateView.Items.cs", "UpdateView.ModelData.cs", "UpdateView.WhatsNew.cs", "TraySettings.cs", "WidgetLook.cs", "TraySettingsWindow.cs", "TrayNotice.cs", "TrayHost.cs",
        "MainWindow.Route.cs", "MainWindow.Settings.cs", "MainWindow.Actions.cs", "MainWindow.Nav.cs", "MainWindow.Scan.cs", "MainWindow.TitleBar.cs", "MainWindow.cs", "CommandPalette.cs", "CrashNotice.cs", "Dialogs.Transfer.cs", "Dialogs.WhatsNew.cs", "FileView.cs", "MarkdownView.Images.cs", "MarkdownView.Preview.cs", "AlertPopup.cs", "AppHost.Alerts.cs", "VelopackUpdater.cs", "UsageWidget.Rows.cs", "UsageWidget.Settings.cs", "UsageWidget.cs", "OklchTab.cs", "HueWheel.cs", "AnsiPalettes.cs",
        "KeyNames.cs"
    ];

    /// <summary>Values that look like text but are data (a level's name in the scan, a style class); per file, since the same word can be a text in another.</summary>
    private static readonly HashSet<(string File, string Value)> _data =
    [
        ("Levels.cs", "System"), ("Levels.cs", "Local"), ("Levels.cs", "Project"), ("Levels.cs", "User"),   // the values in the scan
        ("SearchHelp.cs", "git review"), ("SearchHelp.cs", "\\\"code review\\\""), ("SearchHelp.cs", "has:mcp keyword:git"),   // what is typed in the search
        ("HealthView.cs", "Skills"), ("HealthView.cs", "Plugins"), ("HealthView.cs", "Projects"), ("HealthView.cs", "Safety"), ("HealthView.cs", "Config files"), ("HealthView.cs", "Models"), ("HealthView.Uses.cs", "Skill"), ("HealthView.RemoveHook.cs", "Plugin"), ("HealthView.Unused.cs", "Skill"), ("HealthView.Unused.cs", "Command"), ("HealthView.Unused.cs", "Agent"), ("HealthView.Unused.cs", "Plugin"), ("HealthView.cs", "Plugin"),   // HealthIssue.Area
        ("AppActions.cs", "Apps"), ("AppActions.cs", "User"), ("AppActions.cs", "Project"), ("AppActions.cs", "Copied from "), ("AppActions.cs", "Moved to the backups folder"),   // a route, levels, and what History records
        ("ItemBrowser.cs", "Plugin"), ("ItemBrowser.cs", "Skill"), ("ItemBrowser.cs", "Command"), ("ItemBrowser.Panel.cs", "Plugin"), ("ItemBrowser.Panel.cs", "Skill"), ("ItemBrowser.Panel.cs", "Command"),   // Item.Kind
        ("UseCells.cs", "Used"), ("UseCells.cs", "Not used"), ("UseCells.cs", "Not known"), ("ItemBrowser.UseColumns.cs", "Agent"), ("ItemBrowser.UseColumns.cs", "Skill"),
        ("ItemBrowser.Uses.cs", "Plugin"), ("ItemBrowser.Uses.cs", "Skill"), ("ItemBrowser.Uses.cs", "Command"), ("ItemBrowser.Uses.cs", "Agent"), ("McpView.Uses.cs", "Mcp"), ("HooksView.Uses.cs", "Hooks"), ("HooksView.Time.cs", "runs"), ("HooksView.Time.cs", "time"),   // the Used filter's values, an invoker, kinds, pages
        ("ItemBrowser.Updates.cs", "Plugin"), ("ItemBrowser.Updates.cs", "Skill"), ("ItemBrowser.Updates.cs", "Not checked"), ("ItemDetail.cs", "Plugin"), ("ItemDetail.cs", "Skill"), ("ItemDetail.Sections.cs", "Skill"), ("ItemDetail.Updates.cs", "Skill"),
        ("LibraryView.cs", "Plugin"), ("LibraryView.cs", "Skill"), ("LibraryView.cs", "Command"), ("SkillFilter.cs", "Skill"), ("SkillFilter.cs", "Agent only"), ("SkillFilter.cs", "User only"), ("SkillFilter.cs", "Agent and User"), ("ItemNames.cs", "Agent only"), ("ItemNames.cs", "User only"), ("ItemNames.cs", "Agent and User"), ("ItemNames.cs", "Bundled"), ("ItemNames.cs", "Folder"),
        ("UpdateView.Plugins.cs", "Skill"), ("UpdateView.Skills.cs", "git pull --ff-only"), ("UpdateView.ToolSkills.cs", "skills update"), ("UpdateView.Skills.cs", " did not run"), ("UpdateView.Skills.cs", "{did} failed (exit {code})"), ("UpdateView.Skills.cs", "{did}: not changed"),   // what History records
        ("SourceCell.cs", "Plugin"), ("PermissionsView.Keys.cs", "Rules"), ("PermissionsView.Keys.cs", "Keys"),
        ("PermissionsView.cs", "Mode"), ("PermissionsView.cs", "Allow"), ("PermissionsView.cs", "Ask"), ("PermissionsView.cs", "Deny"), ("PermissionsView.cs", "Sandbox"), ("PermissionsView.cs", "Hook"), ("PermissionsView.cs", "Health"),
        ("McpView.cs", "Warning"), ("HooksView.cs", "Warning"), ("Widgets.Filters.cs", "Pressed"),
        ("AppsView.cs", "Plugin"), ("AppsView.cs", "Skill"), ("AppsView.cs", "Command"), ("AppsView.cs", "Agent"), ("AppsView.cs", "Config"), ("AppsView.cs", "Installed"), ("AppsView.cs", "Not found"), ("AppsView.cs", "Auto"), ("AppsView.Filters.cs", "Installed"), ("AppsView.Providers.cs", "Not known"), ("AppsView.Updates.cs", "App"), ("AddAppDialog.cs", "User"), ("AddAppDialog.cs", "My Agent"), ("AppDetailView.Configs.cs", "Config"), ("AppDetailView.Usage.cs", "Usage"), ("AppDetailView.cs", "Apps"), ("AppDetailView.cs", "Usage"), ("AppDetailView.cs", "Project"), ("AppDetailView.cs", "Local"), ("AppDetailView.cs", "User only"), ("AppDetailView.cs", "Agent only"), ("AppDetailView.cs", "Plugin"), ("AppDetailView.cs", "Skill"), ("HoldsCell.cs", "Mcp"), ("ConfigPanel.cs", "Saved in the editor"),
        ("ProjectView.Git.cs", "Git"), ("ProjectView.Limits.cs", "Instructions"), ("ProjectView.Memory.cs", "Memory"), ("ProjectView.cs", "Skill"), ("ProjectView.cs", "Command"), ("ProjectView.cs", "Agent"), ("ProjectView.cs", "Config"), ("ProjectView.cs", "Overview"), ("ProjectView.cs", "Sessions"), ("ProjectView.cs", "Instructions"), ("ProjectView.cs", "Skills"), ("ProjectView.cs", "Commands"), ("ProjectView.cs", "Files"), ("ProjectView.cs", "Servers"), ("ProjectView.cs", "Memory"), ("ProjectView.cs", "Projects"), ("ProjectChecksSection.cs", "Not pinned"), ("MainWindow.Projects.cs", "Projects"), ("MainWindow.Projects.cs", "Dashboard"), ("ContextSection.Export.cs", "Export to AGENTS.md, from "),
        ("ItemNames.cs", "App"), ("ItemNames.cs", "Plugin"), ("ItemNames.cs", "Skill"), ("ItemNames.cs", "Command"), ("ItemNames.cs", "Agent"), ("ItemNames.cs", "Config"), ("ItemNames.cs", "MCP server"), ("ItemNames.cs", "LSP server"), ("ItemNames.cs", "Hook"), ("ItemNames.cs", "Server"), ("ItemNames.cs", "Settings"), ("ItemNames.cs", "MCP servers"), ("ItemNames.cs", "Ignore"), ("ItemNames.cs", "Hooks"), ("ItemNames.cs", "Instructions"), ("DashboardView.Plugins.cs", "Plugin"), ("DashboardView.Tiles.cs", "Added"), ("DashboardView.Tiles.cs", "Removed"), ("DashboardView.Tiles.cs", "Edited"), ("DashboardView.Tiles.cs", "MCP server"), ("DashboardView.Tiles.cs", "LSP server"), ("DashboardView.Tiles.cs", "Hook"), ("DashboardView.Tiles.cs", "Hooks"), ("DashboardView.Tiles.cs", "Mcp"), ("DashboardView.Toolkit.cs", "Server"), ("DashboardView.Toolkit.cs", "Mcp"), ("DashboardView.Updates.cs", "Skill"), ("DashboardView.Updates.cs", "App"), ("DashboardView.Updates.cs", "Plugin"), ("DashboardView.cs", "Apps"), ("DashboardView.cs", "Skill"), ("DashboardView.cs", "Plugin"), ("AiFoldersSection.cs", "Command"), ("AiFoldersSection.cs", "Agent"), ("AiFoldersSection.cs", "Skill"), ("AiFoldersSection.cs", "Plugin"), ("AiFoldersSection.cs", "Settings"), ("AiFoldersSection.cs", "MCP servers"), ("AiFoldersSection.cs", "Instructions"), ("AiFoldersSection.cs", "Ignore"), ("AiFoldersSection.cs", "Hooks"), ("ClaudeSettingsSection.cs", "Never"), ("HookFlows.cs", "Claude Code"), ("HookFlows.cs", "Gemini CLI"), ("HookFlows.cs", "Setup"), ("HookFlows.cs", "Elicitation"), ("HookFlows.cs", "Notification"), ("HookFlows.cs", "Stop"), ("HookFlows.cs", "Cursor"), ("HookFlows.cs", "Copilot"), ("HookFlows.cs", "Antigravity"), ("HookFlows.cs", "Kiro"), ("HookFlows.cs", "Manual"), ("UpdateNames.cs", "App"), ("UpdateNames.cs", "Plugin"), ("UpdateNames.cs", "Skill"),
        ("SetupSyncView.Grid.cs", "Setup"), ("SetupDiffView.Copy.cs", "User"), ("SetupDiffView.Copy.cs", "Setup"), ("SetupDiffView.Replace.cs", "Setup"), ("SetupDiffView.Save.cs", "Skill files · changes saved"), ("SetupDiffView.Save.cs", "Instruction file · changes saved"), ("SetupDiffView.Save.cs", "Copied from "), ("SetupDiffView.Save.cs", "Setup"), ("SetupDiffView.cs", "Setup"),
        ("UsageCard.cs", "Default"), ("UsageCard.cs", "Models"),
        ("SingleInstance.cs", "app.lock"),
        ("LimitNames.cs", "Weekly"), ("LimitNames.cs", "Daily"), ("LimitNames.cs", "Extra usage"), ("LimitNames.cs", "Limit"), ("LimitsView.Resets.cs", "Weekly"),
        ("ModelsView.Benchmarks.cs", "Settings:Benchmarks"), ("ModelsView.Compare.cs", "Compare"), ("ModelsView.Value.cs", "Settings:Benchmarks"), ("ModelsView.cs", "Catalog"), ("ModelsView.cs", "Compare"), ("ModelsView.cs", "Value"), ("ModelsView.cs", "Providers"), ("ModelsView.cs", "Added by you"), ("ModelsView.cs", "Changed by you"), ("ModelsView.cs", "Model data"),
        ("LogsView.Files.cs", "Project"), ("ReadableLog.Lines.cs", "yyyy-MM-dd HH:mm:ss"), ("LogsView.Files.cs", " and {gone.Count - 3} more"), ("LogsView.Files.cs", "file"), ("LogsView.cs", "Logs"), ("LogViewer.Bookmarks.cs", "Skill"), ("LogViewer.Bookmarks.cs", "Mcp"), ("LogViewer.Bookmarks.cs", "Models:"), ("LogViewer.Export.cs", "Markdown"), ("LogViewer.Export.cs", "HTML"), ("LogViewer.Follow.cs", "8 MB"), ("LogViewer.Follow.cs", "256 KB"), ("LogViewer.Follow.cs", "{e.Text} {e.Detail}"), ("LogViewer.Load.cs", "8 MB"), ("LogViewer.Load.cs", "256 KB"), ("LogViewer.Search.cs", "{e.Text} {e.Detail}"), ("LogViewer.Search.cs", "{b} B"), ("LogViewer.Search.cs", "{b / 1024.0:0.#} KB"), ("LogViewer.Search.cs", "{b / 1048576.0:0.#} MB"), ("LogViewer.Search.cs", "{b / 1073741824.0:0.#} GB"), ("LogViewer.SessionSearch.cs", "{e.Text} {e.Detail}"), ("LogViewer.cs", "Aa"), ("ReadableLog.Graph.cs", "Auto"), ("ReadableLog.Lines.cs", "{char.ToUpperInvariant(role[0])}{role[1..]} {level.Count():N0}"),
        ("FontNames.cs", "Text"), ("FontNames.cs", "Titles"), ("FontNames.cs", "Tables and labels"), ("FontNames.cs", "Menu"), ("FontSetting.cs", "Unknown font setting \\\"{key}\\\""), ("SettingsView.cs", "Alerts"), ("SettingsView.cs", "Language"), ("LanguageSection.cs", "English"), ("Dialogs.LanguageCopy.cs", "English"), ("LanguageSection.Files.cs", "{Page}:{(made.Into is { } into ? OwnLanguages.Mine.Start(into, made.Name) : OwnLanguages.Mine.Copy(EnglishTexts.File, made.Name)).Id}"), ("MainWindow.Language.cs", "Dashboard"), ("MainWindow.Language.cs", "Skill"), ("MainWindow.Language.cs", "Plugin"), ("MainWindow.Language.cs", "Command"), ("MainWindow.Language.cs", "Agent"), ("LanguageSection.Files.cs", "English"), ("SettingsView.cs", "App visibility"), ("SettingsView.cs", "Appearance"), ("SettingsView.cs", "Benchmarks"), ("SettingsView.cs", "Export and import"), ("SettingsView.cs", "History"), ("SettingsView.cs", "Network"), ("SettingsView.cs", "Projects"), ("SettingsView.cs", "Tags"), ("SettingsView.cs", "Tray"), ("SettingsView.cs", "Updates"), ("SettingsView.cs", "Usage archive"), ("SettingsView.cs", "Usage limits"), ("SettingsView.cs", "About"), ("AppearanceSection.cs", "General"), ("AppearanceSection.cs", "Colors"), ("ColorSettings.Samples.cs", "AI Stackprint"), ("ColorSettings.Samples.cs", "08:41:07 new line"), ("ColorSettings.Samples.cs", "name: review"), ("ColorSettings.Samples.cs", "+ allow: Read"), ("ColorSettings.Samples.cs", "− allow: Bash"), ("ColorSettings.Choices.cs", "const name = \\\"skill\\\";"), ("ColorSettings.Choices.cs", "error "), ("ColorSettings.Choices.cs", "ok "), ("ColorSettings.Choices.cs", "warn "), ("ColorSettings.Choices.cs", "exit 0"),
        ("RuleDialog.Conditions.cs", "points"), ("RuleDialog.Preview.cs", "AI Stackprint"),
        ("NetworkSection.cs", "Settings:Benchmarks"), ("BenchmarksSection.cs", "Artificial Analysis"), ("CreditsSection.cs", "Framework"), ("CreditsSection.cs", "Editor"), ("CreditsSection.cs", "Icons"), ("CreditsSection.cs", "Data"), ("CreditsSection.cs", "Build"), ("CreditsSection.cs", "Fonts"), ("UpdateView.WhatsNew.cs", "{g.Items.Count} {g.Title.ToLowerInvariant()}"), ("WidgetLook.cs", "App"), ("WidgetLook.cs", "Light"), ("WidgetLook.cs", "Dark"), ("TrayNotice.cs", "AI Stackprint"), ("TrayHost.cs", "AI Stackprint"),
        ("MainWindow.Route.cs", "Dashboard"), ("MainWindow.Route.cs", "Apps"), ("MainWindow.Route.cs", "App"), ("MainWindow.Route.cs", "Plugin"), ("MainWindow.Route.cs", "Skill"), ("MainWindow.Route.cs", "Command"), ("MainWindow.Route.cs", "Agent"), ("MainWindow.Route.cs", "Settings"), ("MainWindow.Route.cs", "Projects"), ("MainWindow.Route.cs", "Usage"), ("MainWindow.Route.cs", "Models"), ("MainWindow.Route.cs", "Logs"), ("MainWindow.Route.cs", "Health"), ("MainWindow.Route.cs", "Hooks"), ("MainWindow.Route.cs", "Permissions"), ("MainWindow.Route.cs", "Mcp"), ("MainWindow.Route.cs", "Setup"), ("MainWindow.Route.cs", "About"), ("MainWindow.Settings.cs", "Appearance"), ("MainWindow.Settings.cs", "Dashboard"), ("MainWindow.Settings.cs", "Settings"), ("MainWindow.Settings.cs", "About"), ("MainWindow.Actions.cs", "Dashboard"), ("MainWindow.Actions.cs", "Apps"), ("MainWindow.Actions.cs", "Plugin"), ("MainWindow.Actions.cs", "Skill"), ("MainWindow.Actions.cs", "Command"), ("MainWindow.Actions.cs", "Agent"), ("MainWindow.Actions.cs", "Health"), ("MainWindow.Actions.cs", "Mcp"), ("MainWindow.Actions.cs", "Setup"), ("MainWindow.Actions.cs", "Hooks"), ("MainWindow.Actions.cs", "Permissions"), ("MainWindow.Actions.cs", "Usage"), ("MainWindow.Actions.cs", "Models"), ("MainWindow.Actions.cs", "Logs"), ("MainWindow.Actions.cs", "Projects"), ("MainWindow.Nav.cs", "Logs"), ("MainWindow.Scan.cs", "cache load"), ("MainWindow.Scan.cs", "cache save"), ("MainWindow.Scan.cs", "Skill"), ("MainWindow.Scan.cs", "Plugin"), ("MainWindow.TitleBar.cs", "System"), ("MainWindow.TitleBar.cs", "Light"), ("MainWindow.TitleBar.cs", "Dark"), ("MainWindow.TitleBar.cs", "AI Stackprint"), ("MainWindow.cs", "Dashboard"), ("MainWindow.cs", "AI Stackprint"), ("MainWindow.cs", "Permissions"), ("MainWindow.cs", "Providers"), ("MainWindow.cs", "Models"), ("MainWindow.cs", "Skill"), ("MainWindow.cs", "Plugin"), ("MainWindow.cs", "Command"), ("MainWindow.cs", "Agent"), ("CommandPalette.cs", "Dashboard"), ("CommandPalette.cs", "Apps"), ("CommandPalette.cs", "App"), ("CommandPalette.cs", "Plugin"), ("CommandPalette.cs", "Skill"), ("CommandPalette.cs", "Command"), ("CommandPalette.cs", "Agent"), ("CommandPalette.cs", "Settings"), ("CommandPalette.cs", "Projects"), ("CommandPalette.cs", "Usage"), ("CommandPalette.cs", "Models"), ("CommandPalette.cs", "Logs"), ("CommandPalette.cs", "Health"), ("CommandPalette.cs", "Hooks"), ("CommandPalette.cs", "Permissions"), ("CommandPalette.cs", "Mcp"), ("CommandPalette.cs", "Setup"), ("CommandPalette.cs", "About"), ("AlertPopup.cs", "AI Stackprint"), ("UsageWidget.Rows.cs", "Settings:Usage limits"),
        ("ServerTests.cs", "Plugin"), ("Dialogs.ServerTest.cs", "Project"),
        ("WeekCard.Lists.cs", "Skill"), ("WeekCard.Lists.cs", "Agent"), ("WeekCard.Lists.cs", "Command"), ("WeekCard.Projects.cs", "Projects"), ("WeekCard.Lists.cs", "Mcp"), ("WeekCard.Lists.cs", "MCP server"), ("WeekCard.Lists.cs", "LSP server"), ("WeekCard.Lists.cs", "Hook"), ("WeekCard.Lists.cs", "Hooks"), ("WeekCard.Lists.cs", "Health"), ("WeekCard.Lists.cs", "Added"),
        ("ProjectChecksSection.cs", "MCP server"), ("ProjectChecksSection.cs", "LSP server")
    ];

    /// <summary>Files of Core whose texts are phrases (<see cref="Phrase"/>).</summary>
    private static readonly string[] _movedCore =
    [
        "Health.cs", "SafetyScan.cs", "SkillCheck.cs", "ProjectChecks.cs", "ProjectChecks.Config.cs", "ProjectChecks.Files.cs", "ProjectChecks.Nested.cs", "ProjectChecks.Shared.cs", "ModelRetirement.cs", "CleanupPeriod.cs",
        "ContextHow.cs", "Permissions.cs", "Permissions.Formats.cs", "Hooks.cs", "McpServers.cs", "ConfigSummary.cs", "KeyScan.cs", "ClaudeSettings.cs", "EffortSettings.cs",
        "LimitWords.cs", "AlertMeasures.cs", "AlertMeasures.Pace.cs", "AlertRuleText.cs", "AlertRuleCheck.Editor.cs", "AlertRules.Preview.cs", "AlertRules.Texts.cs", "ContextAlerts.cs", "SignInAlerts.cs", "SpendAlerts.cs",
        "Limits.cs", "ClaudeLimits.cs", "LimitProviders.Gemini.cs", "WidgetRows.cs", "NetworkUses.cs", "ServerDefinition.cs", "ServerTest.cs", "ServerProgram.cs", "ServerAddress.cs",
        "GitSkillUpdates.cs", "MarketplaceUpdates.cs", "NpmUpdates.cs", "ToolSkillUpdates.cs", "ToolSkill.cs", "SkillsLock.cs", "UpdateChecker.cs", "UpdateManager.cs", "UpdateCheck.cs", "BenchmarkUpdate.cs", "ModelDataUpdate.cs", "LanguageUpdate.cs", "LanguageList.cs", "LanguagePacks.cs",
        "PluginManager.cs", "SkillManager.cs", "ConfigEditor.cs", "JsonTextEdit.cs", "FileChangedException.cs", "SetupSync.cs", "SetupSync.Replace.cs", "SetupDiff.cs", "ChangeBackups.Restore.cs", "ScanDiff.cs", "DataImport.cs", "ImportLabels.cs",
        "ModelCatalog.Edit.cs", "ModelCatalog.Overrides.cs", "SettingsStore.cs", "ProjectStore.cs", "AppCatalog.cs", "LogTrash.cs",
        "FontRoles.cs", "FontWeights.cs", "FontRuleSet.cs", "Providers.cs", "ProviderUse.cs", "RouteScan.cs", "AppProviders.cs", "SessionGraph.cs"
    ];

    /// <summary>As <see cref="_data"/>, for <see cref="_movedCore"/>: item kinds, levels and areas are values there; also what History records.</summary>
    private static readonly HashSet<(string File, string Value)> _dataCore =
    [
        ("Health.cs", "Claude Code skill list"),
        ("ServerDefinition.cs", "Authorization"), ("ServerDefinition.cs", "Bearer "), ("ServerAddress.cs", "Accept"),
        ("ProjectChecks.Config.cs", "Bash"),
        ("ProjectChecks.Shared.cs", "Claude Code"), ("ProjectChecks.Shared.cs", "Gemini CLI"), ("ProjectChecks.Shared.cs", "Qwen Code"),
        ("SpendAlerts.cs", ", _en)}|{Start(rule.Window, today).ToString("), ("SpendAlerts.cs", "Usage"), ("ClaudeLimits.cs", "Bearer"), ("ClaudeLimits.cs", "Weekly"), ("ClaudeLimits.cs", "Extra usage"),   // a window's name in a reading is a value: LimitWords
        ("LimitProviders.Gemini.cs", "Bearer"), ("LimitProviders.Gemini.cs", "Requests"), ("WidgetRows.cs", "AI Stackprint"), ("LimitWords.cs", "Weekly"), ("LimitWords.cs", "Daily"), ("LimitWords.cs", "Extra usage"), ("LimitWords.cs", "Premium requests"), ("LimitWords.cs", "Limit"), ("Hooks.cs", "Prompt: "), ("McpServers.cs", "Local (user file)"), ("KeyScan.cs", "Signed in"), ("KeyScan.cs", "Set twice"), ("KeyScan.cs", "Plain text"), ("KeyScan.cs", "Not read"), ("KeyScan.cs", "Not set"), ("KeyScan.cs", "Set"),
        ("Permissions.cs", "Warning"), ("Permissions.cs", "Information"), ("Permissions.cs", "None"),
        ("CleanupPeriod.cs", "Claude Code"), ("CleanupPeriod.cs", "{Key} set to {target} (Health › Set to 90 days)"),
        ("BenchmarkUpdate.cs", "Artificial Analysis"), ("ChangeBackups.Restore.cs", "Put back the copy from {Time(record.When)}"), ("ScanDiff.cs", "Stamp"), ("ScanDiff.cs", " server"), ("ProjectChecks.Config.cs", " server"), ("RouteScan.cs", " (Ollama)"), ("ScanDiff.cs", "Added"),
        ("ScanDiff.cs", "Edited"), ("ScanDiff.cs", "Removed"), ("DataImport.cs", "Tags"), ("LogTrash.cs", "Trash"), ("LogTrash.cs", "[Trash Info]\\nPath={Uri.EscapeDataString(path).Replace("),
        ("FontRoles.cs", "Inter"), ("FontRoles.cs", "JetBrains Mono"), ("FontRoles.cs", "Text"), ("FontRoles.cs", "Titles"), ("FontRoles.cs", "Tables and labels"), ("FontRoles.cs", "Menu"), ("FontRuleSet.cs", "Inter"), ("FontRuleSet.cs", "{p.Size:0.##}px {sign}{o:0.##} = {raw:0.##}px"), ("FontRuleSet.cs", "{me.Size:0.##}px"),
        ("Providers.cs", "OpenAI"), ("Providers.cs", "DeepSeek"), ("Providers.cs", "Google"), ("Providers.cs", "Ollama"), ("Providers.cs", "Bedrock"), ("Providers.cs", "Vertex")
    ];

    /// <summary>One word that is a value everywhere in Core: levels, kinds of items, areas of findings.</summary>
    private static readonly HashSet<string> _words =
    [
        "System", "Local", "Project", "User", "Skill", "Skills", "Plugin", "Plugins", "Agent", "Command", "Config", "Hook", "Hooks", "Models", "Projects", "Safety", "Config files",
        "Settings", "MCP servers", "Ignore", "Mcp", "Bash", "Shell", "Mode", "Allow", "Ask", "Deny", "Sandbox", "App", "MCP server", "LSP server"
    ];

    /// <summary>A name with one of these endings is a file, a host or a command, not an id.</summary>
    private static readonly HashSet<string> _files = ["json", "jsonc", "toml", "yaml", "yml", "md", "log", "lock", "sh", "exe", "cmd", "ps1", "db", "py", "js", "com", "seen", "subcommand"];

    [Fact]
    public void Moved_views_have_no_text_of_their_own()
    {
        var bad = new List<string>();
        foreach (var name in _moved)
        {
            Look(Path.Combine(Root(), "src", "App", "Ui", name), s => _data.Contains((name, s)));
        }

        foreach (var name in _movedCore)
        {
            Look(Path.Combine(Root(), "src", "Core", "Services", name), s => _words.Contains(s) || _dataCore.Contains((name, s)));
        }

        void Look(string file, Func<string, bool> known) =>
            bad.AddRange(File.ReadAllLines(file).SelectMany((l, i) => Literals(l).Where(IsText).Where(s => !known(s)).Select(s => $"{Path.GetFileName(file)}:{i + 1}: \"{s}\"")));

        Assert.True(bad.Count == 0, "Text in the code; give it an id in default/strings.json and use T.Get (Phrase.Of in Core):\n" + string.Join("\n", bad));
    }

    [Fact]
    public void Every_id_in_the_code_exists_and_every_text_is_used()
    {
        var code = Directory.GetFiles(Path.Combine(Root(), "src", "App", "Ui"), "*.cs").Concat(Directory.GetFiles(Path.Combine(Root(), "src", "Core", "Services"), "*.cs")).SelectMany(File.ReadAllLines).ToList();
        var unknown = code.SelectMany(l => Ids().Matches(Uncommented(l)).Select(m => m.Groups[1].Value)).Where(id => !EnglishTexts.All.ContainsKey(id)).Distinct();
        Assert.Empty(unknown);
        // An id handed on (a filter's label, a choice between two ids) is a literal too: one of a known section must exist
        var sections = EnglishTexts.All.Keys.Select(id => id.Split('.')[0]).ToHashSet(StringComparer.Ordinal);
        var data = _data.Select(d => d.Value).ToHashSet(StringComparer.Ordinal);   // a file name such as app.lock looks like an id
        Assert.Empty(code.SelectMany(Literals).Where(l => !data.Contains(l) && !_files.Contains(l.Split('.')[^1]) && IdForm().IsMatch(l) && sections.Contains(l.Split('.')[0]) && !EnglishTexts.All.ContainsKey(l)).Distinct());
        var literals = code.SelectMany(Literals).ToHashSet(StringComparer.Ordinal);
        Assert.All(EnglishTexts.All.Keys, id => Assert.Contains(id, literals));
    }

    [Theory]
    [InlineData("Txt(\"No git\")", true)]
    [InlineData("Txt(\"no git here\")", true)]
    [InlineData("Txt(\"Pick a color\")", true)]
    [InlineData("Txt(\"Opacity, 0 to 100\")", true)]
    [InlineData("label + \" (on)\"", true)]
    [InlineData("Txt(\"Checking…\")", true)]
    [InlineData("$\"{(int)ago.TotalHours} h ago\"", true)]
    [InlineData("\"Yesterday \" + time", true)]
    [InlineData("\"Open \" + name", true)]
    [InlineData("$\"{f.Where} · line {f.Line}\"", true)]
    [InlineData("Txt($\"{n} warnings\")", true)]
    [InlineData("T.Get(\"projects.title\")", false)]
    [InlineData("x.Go(\"Project:\" + path)", false)]
    [InlineData("n.ToString(\"N0\")", false)]
    [InlineData("var a = 1;   // \"Some words here\"", false)]
    public void Text_is_told_from_names_and_formats(string line, bool text) => Assert.Equal(text, Literals(line).Any(IsText));

    private static IEnumerable<string> Literals(string line) => Strings().Matches(Uncommented(line)).Select(m => m.Groups[1].Value);

    private static string Uncommented(string line) => Comment().Replace(line, "");

    /// <summary>Two words, a capitalized word, or a word after a value; not ids, icon names, routes or formats.</summary>
    private static bool IsText(string s) => Text().IsMatch(s);

    private static string Root([System.Runtime.CompilerServices.CallerFilePath] string here = "")
    {
        var d = new DirectoryInfo(Path.GetDirectoryName(here)!);
        while (d != null && !File.Exists(Path.Combine(d.FullName, "AiStackprint.slnx")))
        {
            d = d.Parent;
        }

        return d?.FullName ?? throw new DirectoryNotFoundException("AiStackprint.slnx not found above the test folder");
    }

    [GeneratedRegex(@"\p{L}{2,}[,.;:]?\s+\p{L}{2,}|\p{L}{2,},?\s+\p{L}\s+\p{L}{2,}|\p{L}{3,},?\s+\d+\s+\p{L}{2,}|\p{L}{2,} · \p{L}{2,}|^\s\(?\p{L}{2,}\)?$|^\p{Lu}\p{Ll}+[….?!]?$|^\p{Lu}\p{Ll}+:?\s+$|\}\s*\p{L}{2,}|\}[\s·,(]+\p{L}+\s|\p{L}{2,}:?\s+\{")]
    private static partial Regex Text();

    [GeneratedRegex("\"((?:[^\"\\\\]|\\\\.)*)\"")]
    private static partial Regex Strings();

    [GeneratedRegex(@"^\s*//.*|\s//\s.*")]
    private static partial Regex Comment();

    [GeneratedRegex(@"^[a-z]\w*(\.\w+)+$")]
    private static partial Regex IdForm();

    [GeneratedRegex("\\b(?:T\\.Get|Phrase\\.Of)\\(\"([^\"]+)\"")]
    private static partial Regex Ids();
}
