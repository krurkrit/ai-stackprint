# Feature map

Start here to find the code for a feature without searching. Each row: what the user sees, the route (`MainWindow.Go("<route>")`), the Core services, the UI files, the data or setting behind it, and the tests. Details for each area are in `architecture.md` (search its heading); product rules in `decisions.md`.

## Layers

```mermaid
flowchart LR
  subgraph Data["Data (default/ + ~/.ai-stackprint)"]
    A[apps.json] --- S[settings.json] --- M[models.json]
  end
  subgraph Core["src/Core (no Avalonia)"]
    SC[Scanner + IPluginReader] --> R[ScanResult: Items, Apps, Mcp, Hooks, Health]
    SV[Services: Usage, Limits, Logs, Context, Checks]
  end
  subgraph App["src/App/Ui (Avalonia, C# only)"]
    MW[MainWindow routes] --> V[Views] --> W[W widgets, Table, Tokens, Theme]
  end
  Data --> SC
  R --> MW
  SV --> V
  T[tools/ModelData + models.yml] -->|weekly PR| M
```

Rules that shape every change: the scanner is read-only; only `SkillManager`, `PluginManager`, `ConfigEditor`, `LogTrash`, `DataImport` write, after a confirm dialog; Core never references UI; no per-app `if` in `Scanner` (add data to `default/apps.json`).

## Core vocabulary

| Term | Meaning |
|---|---|
| App / `AppDefinition` | an AI tool (Claude Code, Cursor …) described in `apps.json`; `AppInfo` = found on this machine or not |
| Item (`Item`, `Kind`) | one scanned thing: `Skill`, `Plugin`, `Config`, `Command`, `Agent`. Rows of `Command` and `Agent` have a page each (routes `Command`, `Agent`) |
| Level | System, Local, Project, User; always listed in `Levels.Order` (highest priority first) |
| Server | an MCP or LSP server (`McpServer.Kind`); page title "Servers", route `Mcp` |
| Hook | an event handler from a settings or hook file or plugin (`Hook`) |
| Finding | a Health result: warning or guideline (`Health`, `SkillCheck`, `SafetyScan`, `ProjectChecks`) |
| Ctx (`x`) | what a view gets: scan result, `Go`, `Open`, counts, limits, owner window |

## Pages and features

| Feature | Route (nav label) | Core | UI | Data / setting | Tests |
|---|---|---|---|---|---|
| Overview tiles, charts, "Changed since" | `Dashboard` | `ScanDiff`, `Fingerprint`, `ItemAuthor`, `PluginParts`, `AppToolkit` | `DashboardView` (+`.Loading`, `.Plugins`, `.Stack`), `FlowChart` (+`.Layout`, `.Paint`, `.Fade`), `DashboardView.Categories`, `DotBurst`, `LimitsView.Strip` (+`.Today`) | `cache/last-scan.json` | `PagesTests`, `RevealTests`, `AppToolkitTests`, `AppToolkitCardTests` |
| App list, group, filters | `Apps` | `AppCatalog`, `Scanner`, `AppFolderProbe` (Add app: what a config folder holds) | `AppsView`, `AddAppDialog` | `apps.json` (custom `custom.` ids) | `PagesTests`, `AppFolderProbeTests`, `DialogChromeTests` |
| One app: plugins, skills, config files (filter by Level, Project) | `App:<id>` | `Scanner`, `UsageReport` | `AppDetailView`, `UsageCard`, `LimitsView`, `AppActions`, `DayBars` | `default/apps.json` | `PagesTests` |
| Plugins list + detail | `Plugin` | `PluginReaders*`, `PluginManifests`, `PluginManager` | `LibraryView`, `ItemBrowser`, `DetailPanel`, `SkillFilter` | app's `plugins` field | `PluginReadersTests`, `PluginManagerTests` |
| Skills list + detail, add/remove | `Skill` | `Scanner.Skills`, `SkillManager`, `SkillDoc`, `SkillMatch`, `ItemSearch`, `SearchQuery` | `LibraryView`, `ItemBrowser`, `DetailPanel` | app's `skills`; removed skills go to `backups/skills/` | `ScannerTests`, `SkillManagerTests`, `ItemSearchTests` |
| Commands list, Agents list | `Command`, `Agent` | `Scanner.Parts`, `PluginContents` | `LibraryView(kind "Command" / "Agent")` | app's `commands`, `agents`; plugin `commands/` `agents/` | `ScannerPartsTests`, `PluginContentsTests` |
| Agents sync: what differs between apps (instruction file, skills, servers), compare with both sides as editors (type, Save, Discard, copy a change across), create a skill or instruction file for an app without it, replace a whole skill, Restore (Backups opens History) | `Setup`, `Setup:kind\|name` | `SetupCompare`, `SetupDiff`, `SetupSync`, `ChangeBackups`, `SkillManager` | `SetupSyncView`, `SetupDiffView`, `ChangeRestore` | none | `SetupCompareTests`, `SideDiffTests`, `ChangeBackupsTests`, `SetupSyncViewTests` |
| Servers (MCP, LSP) | `Mcp` | `McpServers` (+`.Plugins`, `.Toml`) | `McpView`, `SourceCell`, `HoldsCell` | app's `configs` (`kind: "mcp"`) | `McpServersTests`, `McpViewTests` |
| Hooks | `Hooks` | `Hooks` (+`.Kiro`), `HookScript` | `HooksView` | app's `configs` (`kind: "hooks"`) | `HooksTests`, `HooksViewTests` |
| Tags (your own labels on skills, plugins, servers, projects) | Skills, Plugins, Servers (labels, Tag filter, right-click › Tags), detail panel, a project's page and its side menu entry, Settings › Tags | `Tags` (+`.Transfer`), `TagStore` | `TagUi`, `TagsSection` | `tags.json` (exported with Projects) | `TagsTests`, `TagsUiTests` |
| Lines changed (lines the agent added and removed, by kind, project and session) | `Usage` (card), a project's Overview, the log viewer's header | `LineCount`, `LinesChanged`, `ILogParser.Edits` | `LinesCard`, `ProjectView.Lines`, `LogViewer.Lines` |
| Providers (apps and models by provider, the route, Not matched) | `Models` (Providers tab), an app's page | `Providers`, `RouteScan` | `ModelsView.Providers`, `ProviderCards`, `AppDetailView.Provider` |
| Keys and sign-in (where each app's credentials are set, never the value) | `Permissions` (Keys and sign-in tab), an app's page | `KeyScan` (+`.Files`) | `PermissionsView.Keys`, `KeysTable`, `AppDetailView.Keys` | app's `keys` in apps.json | `KeyScanTests`, `KeysTableTests` |
| Permissions (modes, allow / ask / deny, sandbox, guarding hooks) | `Permissions` | `Permissions` (+`.Formats`), `Hooks` | `PermissionsView` | app's `configs` (`kind: "settings"`) | `PermissionsTests`, `PagesTests` |
| Usage (tokens, cost, days); an app opened from it is `Usage:<id>` (Usage › app: only its limits and usage) | `Usage`, `Usage:<id>` | `UsageReport`, `UsageStats`, `UsageHours`, `UsageMap`, `OpenCodeUsage`, `ModelCatalog` | `UsageView`, `UsageView.Heat`, `WorkHours`, `AppDetailView.Usage`, `UsageCard`, `DayBars` | app's `usage` parser; settings | `UsageTests`, `UsagePricingTests`, `UsageHoursTests`, `UsageMapTests`, `UsageViewTests` |
| Running sessions: how full each one's context is (warns from 80 %) | card on Usage › app | `LiveSessions` | `LiveSessionsCard` | session logs | `LiveSessionsTests` |
| Provider outages on a limits card (opt-in network) | Plan & limits card; Settings › Usage limits | `ProviderStatus` | `LimitsView`, `LimitsView.Consent` | `checkStatus` | `ProviderStatusTests` |
| Live limits (opt-in network) | strip on Dashboard, card on Usage › app | `Limits`, `LimitProviders*` (the card also shows the signed-in email, `showAccount`) | `LimitsView` | Settings › Usage limits, app's `limits` | `LimitsTests` |
| A second Claude Code or Codex account (its own folder and card) | "Add account" on the Plan & limits card | `LimitAccounts`, `ILimitProvider.CredentialIn`, `AppState.LimitDefs` | `LimitsView.Accounts` | `limitAccounts` | `LimitAccountsTests` |
| Sign in button on a limits card (Claude Code, Codex): runs the app's own login in a terminal | Plan & limits card on Usage › app | `ILimitProvider.SignIn`, `SignInTerminal` | `LimitsView.SignIn` | none | `SignInTerminalTests`, `LimitsSignInTests` |
| Limit resets (Codex): pace to use each before it expires | Limit resets card under Plan & limits on Usage › app | `LimitReset`, `ResetPlan`, `CodexLimits.Resets`, `LimitsService.ReadResets` | `LimitsView.Resets`, `ResetChart`, `UseLine` | (read live; not saved) | `LimitResetsTests`, `LimitResetsViewTests` |
| Usage archive (counts of past days kept after the tool deletes its logs; 90 days) | Usage page and Usage card (faded days; 90 days switch), a card per app with no token counts (Cursor, Gemini CLI, Copilot: percent of plan per day from the limit readings), Settings › Usage archive (switch, 30/60/90 days, size, Open folder, Clear), Export and import (part "Usage archive") | `UsageArchive` (`Apply`, `Merge`, `Clear`), `UsageReport`, `DataExport`, `DataImport` | `UsageView`, `UsageCard`, `DayBars`, `ReadingsCard`, `UsageArchiveSection` | `~/.ai-stackprint/usage`; settings `usageArchiveEnabled`, `usageArchiveDays` | `UsageArchiveTests`, `UsageArchiveSectionTests`, `DataTransferTests`, `LimitHistoryTests`, `UsageViewTests` |
| Weekly pace (use vs. even pace, 5-hour pace, forecast) | Plan & limits card on Usage › app | `LimitHistory`, `LimitPace` (`LimitPacing`) | `LimitsView.Pace`, `PaceChart` | `cache/limits/YYYY-MM.jsonl` | `LimitPaceTests`, `LimitHistoryTests`, `LimitPaceViewTests` |
| Tray icon, menu, close to tray, one copy, start at login | tray; Settings › Tray and the tray menu's Settings | — | `AppHost`, `TrayHost`, `TrayIconArt`, `TrayNotice`, `TraySettingsWindow`, `MainWindow.Tray`, `SingleInstance`, `LoginItem`, `LimitsTimer` | `trayEnabled`, `startAtLogin` | `TrayWidgetTests` |
| Usage widget | its own window; gear pop-up (`TraySettings.Widget`) | `WidgetRows`, `WidgetPlacement` | `UsageWidget` (+`.Rows`, `.Settings`), `WidgetLook` (own theme and colors), `TraySettings` | `widget*` settings; `state.json` `widgetPosition` | `WidgetRowsTests`, `WidgetPlacementTests`, `TrayWidgetTests` |
| Limit alerts | system notifications (Windows toasts; our pop-up elsewhere) | `AlertRules` (+`.Tree`, `.Texts`), `AlertMeasures`, `AlertContext`, `AlertRuleCheck`, `AlertRuleMigration`, `AlertRuleText`, `SpendAlerts` (cost of a day or month, all or one project), `ContextAlerts` (instruction files near the limit), `SignInAlerts` (sign-in needed), `ContextUse`; models `AlertRule`, `AlertNode`, `AlertHours` | `AppHost.Alerts` (+`CheckContextAlerts`, `CheckSignIn`), `AlertsSection` (Settings › Alerts), `LimitsView.AlertMe` (Alert me… on the limits card), `RuleDialog` (+`.Conditions`, `.Events`, `.Preview`), `AlertHoursPick`, `Notifier` (+`.Windows`, `.WinRt`), `AlertPopup` | `alertsEnabled`, `alertRules`, `alertHours`; `state.json` `alertsSent`, `alertsPausedUntil` | `AlertRulesTests` (+`.Custom`), `AlertRuleSettingsTests`, `AlertRuleEditorTests`, `ContextAlertsTests`, `SpendAlertsTests`, `SignInAlertsTests`, `TrayWidgetTests` (+`.AlertRules`, `.SpendRule`, `.AlertMe`) |
| Models and prices; compare 2 to 4 models on radar charts (sizes and prices; Benchmarks); price against score (Value tab) | `Models`, `Models:<name>` | `ModelCatalog*`, `ModelInfo`, `ModelRetirement`, `ModelDataUpdate`, `ModelCompare`, `BenchmarkCompare`, `BenchmarkStore`, `ModelValue` | `ModelsView` (+`.Compare`, `.Benchmarks`, `.Value`), `RadarChart`, `ValueChart`, `Dialogs.Model` | `default/models.json`, `~/.ai-stackprint/models.json`, `cache/models.json` | `ModelCatalogTests`, `ModelCatalogEditTests`, `ModelsViewTests`, `ModelsViewValueTests`, `ModelValueTests`, `tests/ModelData.Tests` |
| Logs list, viewer, search, delete | `Logs`, `Logs:<id>` | `LogReader`, `LogWindow` (the part of a long log shown, moved as you scroll), `LogParts` (a text log's numbered files), `LogParsers`, `ClaudeSessionParser`, `CodexSessionParser`, `LogSearch`, `LogQuery`, `LogSummary`, `LineLogs` (text logs), `SessionGraph` (sub-agent branch layout), `SessionAgents` (Claude Code's sub-agent files merged into the session), `StepReferences` (what a step points at), `Bookmarks` (stars and notes, `state.json`), `SessionExport` (Markdown/HTML, changed files), `LogFolderWatcher`, `LogTrash` | `LogsView`, `LogsView.Sessions`, `SessionDots` (+`.Files`, `.Watch`), `LogViewer*`, `ReadableLog*`, `LogSummaryCard`, `AgentGraphCell` | app's `logs`; deleting uses the Recycle Bin | `LogReaderTests`, `LogParsersTests`, `LogQueryTests`, `LogWindowTests`, `LogsViewTests`, `LogSearchGoToTests` |
| History (Settings › History): what the app itself changed, with Restore; older backups | `Settings:History` | `ChangeBackups` (+ `.List`, `.Restore`), `ChangeRecord`, `ChangeKind`, `ChangeNote`, `OlderBackup` and every writer (`ConfigEditor`, `SkillManager`, `UpdateManager`, `SetupSync`, `DataImport`) | `HistoryView` (+ `.Rows`), `HistoryDetails`, `ChangeRestore` | `~/.ai-stackprint/backups/<kind>-<time>/change.json` | `ChangeHistoryTests`, `ChangeBackupsTests`, `HistoryViewTests` |
| Health (warnings, guidelines, safety; Set to 90 days for Claude Code's `cleanupPeriodDays`) | `Health` | `Health`, `SkillCheck`, `SafetyScan`, `ConfigChecks`, `CleanupPeriod`, `JsonTextEdit`, `ScanCache`, `ProjectHealthCache` | `HealthView` (+ `.Fix`) | Claude Code's `~/.claude/settings.json` (Set to 90 days only, after a confirm) | `SafetyScanTests`, `ScanCacheTests`, `ProjectHealthCacheTests`, `PagesTests`, `CleanupPeriodTests`, `JsonTextEditTests`, `HealthCleanupTests` |
| Project page: context budget, checks, AI folders, Claude settings, export | `Project:<path>` | `ContextBudget`, `ContextRules*`, `ContextHow`, `ContextBlocks`, `ProjectChecks*`, `AiFolders`, `ClaudeSettings`, `AgentsExport`, `GitIgnore`, `ProjectStore` | `ProjectView`, `ContextSection*`, `ProjectChecksSection`, `AiFoldersSection`, `ClaudeSettingsSection` | `projects.json` | `ContextTests`, `ProjectChecksTests`, `AiFoldersTests`, `ClaudeSettingsTests`, `AgentsExportTests` |
| A project's AI apps (asked on Add project, Change on its page) | Add project folder; project page; Settings › Projects | `ProjectApps`, `ProjectStore` | `Dialogs.ProjectApps`, `AppChecklist`, `ProjectAppsSection`, `ProjectView` | `projectApps` setting; `projects.json` `apps` | `ProjectAppsTests`, `ProjectStoreTests`, `PagesTests` |
| Edit and view config files | dialogs and bottom panels | `ConfigEditor`, `ConfigJson`, `ConfigSummary` | `ConfigPanel`, `FileView`, `CodeView` (AvaloniaEdit only here), `MarkdownView` | copies to `backups/configs/` first | `ConfigEditorTests`, `MarkdownViewTests` |
| Settings, appearance, colors | `Settings:<page>`, `About` | `SettingsStore`, `FontRuleSet`, `FontRoles`, `StateStore`, `Contrast`, `Oklch`, `VersionedJson`, `JsonLayers` | `SettingsView`, `AppearanceSection`, `FontSetting`, `ColorSettings`, `ThemeColumns`, `Theme*` (chart palette: `Theme.LightChart` / `DarkChart`) | `default/settings.json` | `SettingsStoreTests`, `FontRolesTests`, `TypeScaleTests`, `ColorSettingsTests`, `FontRuleSetTests`, `FontSettingTests`, `ThemeTests`, `ContrastTests`, `OklchTests` |
| Chart colors (palette per theme, generated colors past it) | `Settings:Appearance` | `PaletteGenerator`, `ChartColors`, `ThemeColors.Chart`, `Oklch`, `ColorCode` | `ChartPaletteSettings`, `HueWheel`, `OklchTab`, `Theme.Slots`, `Theme.SlotKey`, `W.ChartKey` | `default/settings.json` (`light`/`dark` `chart`, `chartColors`) | `PaletteGeneratorTests`, `ChartPaletteSettingsTests`, `OklchTabTests`, `ThemeTests` |
| Export / import of your data | Settings › Export and import | `DataExport`, `DataImport*` | `TransferSection`, `Dialogs.Transfer` | `backups/import-…` | `DataTransferTests`, `TransferDialogTests` |
| Credits (free and open-source projects, licenses, links) | Settings › Credits | `Credits` | `CreditsSection` | `default/credits.json` (a test fails when a NuGet package is not listed) | `CreditsTests` |
| Benchmark scores (Artificial Analysis, your API key) | Settings › Benchmarks, Models page | `BenchmarkUpdate`, `BenchmarkStore` (`cache/benchmarks.json`) | `BenchmarksSection` | off by default; artificialanalysis.ai only; key in `state.json` | `BenchmarkTests` |
| Update checks and updates for apps, Claude Code plugins and skills (daily; npm source per allowed host, marketplace source offline, skills cloned from GitHub through api.github.com, plugin skills follow their plugin) | Settings › Updates, Apps, Plugins and Skills (column, filter, detail panel), the Dashboard's Updates card | `UpdateChecker`, `UpdateSources`, `NpmUpdates`, `MarketplaceUpdates`, `GitSkillUpdates`, `GitRepo`, `GitIndex`, `UpdateManager`, `UpdateSummary`, `Versions` | `UpdateView` (+`.Items`, `.Skills`), `AppsView.Updates`, `ItemBrowser.Updates`, `DetailPanel.Updates`, `DashboardView.Updates` | `checkItemUpdates`, `updateHosts`; apps.json `update`; `cache/updates.json` | `UpdateCheckerTests`, `NpmUpdatesTests`, `MarketplaceUpdatesTests`, `UpdateManagerTests`, `PluginUpdatesViewTests`, `GitSkillUpdatesTests`, `SkillUpdatesViewTests`, `VersionsTests`, `UpdateSettingsTests`, `AppsViewTests`, `UpdateSummaryTests`, `DashboardUpdatesTests` |
| Update check, model data download, updating this app (Update, Update automatically, install on quit) | Settings › Updates, the notice | `UpdateCheck`, `ModelDataUpdate` | `UpdateView` (+`.ModelData`, `.Install`, `.Auto`), `SelfUpdate`, `IAppUpdater`, `VelopackUpdater` | `checkUpdates`, `autoUpdate`, off by default; api.github.com, and github.com only for a download (a click, or Update automatically) | `UpdateCheckTests`, `ModelDataUpdateTests`, `SelfUpdateTests`, `AppUpdateTests` |
| What's new after an update (card once per version; the notes dialog; "What's new in x" on Settings › Updates and About) | the card, Settings › Updates, About | `ReleaseNotes`, `WhatsNew`, `StoredNotes` | `UpdateView.WhatsNew`, `Dialogs.WhatsNew`, `CreditsSection` | `showWhatsNew` (on); no extra call: the notes come with the update check's answer | `WhatsNewTests`, `WhatsNewViewTests` |
| Search and command palette (Ctrl+K) | overlay | `ItemSearch`, `SearchQuery` | `CommandPalette` | none | `SearchHighlightTests` |
| Crash report | on next start | `CrashLog`, `CrashReport` | `CrashNotice` | `logs/crash.log` | `CrashReportTests` |
| Window opens where it was left (size, side, maximized, full screen) | none | `WidgetPlacement`, `MainPlace` (state.json) | `MainWindow.Place` | `MainWindowPlaceTests` |
| Scan cache, start-up speed | none | `ScanCache`, `PerfLog` | `MainWindow.Perf`, `MemoryTrim`, `Reveal`, `Busy` | `cache/scan-cache.json`, `logs/perf.log` | `ScanCacheTests`, `PerfLogTests` |
| Start from the last scan, rescan and check projects on file changes | `Dashboard` | `ScanSnapshot`, `ScanWatcher`, `ScanDiff.Then` | `MainWindow.Scan`, `MainWindow.Watch`, `DashboardView.ShowChanges` | `cache/scan-result.json` | `ScanSnapshotTests`, `MainWindowTests` |

## Model data pipeline (the weekly action)

`.github/workflows/models.yml` (Sundays 12:00 UTC, or Run workflow) downloads LiteLLM's `model_prices_and_context_window.json` at one commit, runs `tools/ModelData` to write **`default/models.json`** (this path; there is no `data/` folder), and opens or updates the pull request `bot/models-update`. The repository must allow Actions to create pull requests (Settings › Actions › General). The app reads the file through `ModelCatalog`; never edit it by hand, change `tools/ModelData` instead.

## Where each kind of change goes

See `recipes.md` for step lists. Quick index: a new app → `default/apps.json`; a new plugin format → `IPluginReader`; a new page → `Ui/*View.cs` + `MainWindow` route and nav + palette + `PagesTests`; a new setting → `default/settings.json` + `Settings`; a new size or color → `Tokens.cs` / `Theme.cs`; list columns → `Cols` in `Table.cs` (`conventions.md`).
