# Architecture

```
default/apps.json ────────────────┐
~/.ai-stackprint/apps.json ───────┴─> AppCatalog.Load() ──> List<AppDefinition>
                                                        │
 project folders (user picks) ──────────────────────────┤
                                                        v
                                   Scanner.Collect(defs, projects)
                                     ├─ detect folders      -> AppInfo (installed?)
                                     ├─ skills               -> skills (SKILL.md or flat *.md)
                                     ├─ commands / agents    -> command and agent files
                                     └─ IPluginReader        -> plugins and extensions (+ their skills): pluginManifest, plugins[]
                                                        │
                                                        v
                                        ScanResult(Items, Apps) -> UI
```

## File map
One line per class (partial files as `.Topic`), sorted by name: search the class name. `W` lives in `Widgets*.cs`. A record, enum or interface that goes with a class has its own file named after it (`LimitWindow.cs`).
- `src/Core/Services`:
  - `AgentsExport` (builds an AGENTS.md from the loaded instruction files)
  - `AiFolders` (the hidden AI folders in a project: apps, contents, size)
  - `AxisScale` (a chart's value axis: the top rounded up to 4 even steps with no extra digits, one unit for the labels)
  - `AppCatalog` (built-in `default/apps.json` + your custom apps in `apps.json`, `custom.` ids; a custom app for a tool that became built in is shadowed; older field names read)
  - `AppFolderProbe` (Add app: what a config folder holds, as rows of the apps.json lists, and the app built from the rows)
  - `Bookmarks` (steps you starred or wrote a note on in the log viewer; `state.json`, this machine only, never exported)
  - `ClaudeSettings` (permission rules and settings by level)
  - `ConfigChecks` (user-level config files)
  - `ConfigEditor` (validated, backed-up saves of config files; `Create` for a new file)
  - `ConfigJson` (JSON with comments; secret-looking values detected and hidden)
  - `ConfigSummary` (what a config file holds: its servers and hooks, the models it names, permission rules, an ignore file's patterns)
  - `ContextHow` (how each app reads its instruction files, in short lines: only what its docs say)
  - `ContextBudget` + `ClaudeContext`, `CodexContext` (what each app loads into context per project; `ContextBudget.Folders`: instruction files in the folders below a start folder; `.More`: Gemini, Copilot, Cursor; `.Agents`: Windsurf, Kiro, Qwen Code, OpenCode)
  - `Contrast` (WCAG ratios)
  - `CrashLog` (crash.log)
  - `CrashReport` (prefilled GitHub issue link for the last crash)
  - `Credits` (+ `Credit`; rows of `default/credits.json`: the open-source projects the app uses)
  - `DataExport` (one file of your settings, model changes, custom apps and projects) + `DataImport` (preview of an export, then backup and merge; `.Apply`) + `ImportLabels` (the preview's words for settings keys and model values: "Check for updates", "Input price")
  - `DataFolder` (`~/.ai-stackprint`: settings and lists, `cache/`, `logs/`, `backups/`; moves an older version's files on start)
  - `FontRoles` (each font setting: label, which of family, size and weight it uses, its limits) + `FontRuleSet` (how each field gets its value: own or from a parent; `.Edit`: loops; `.Json`: the saved form) + `FontRule` (in Models)
  - `GitIgnore` (+ `IgnoreResult`; does git ignore a file: .gitignore, info/exclude, global excludes; no git process)
  - `Glob` (rule-file patterns) + `ProjectFiles` (a project's file list)
  - `Hooks.Antigravity` (Antigravity CLI's hooks.json)
  - `Hooks` (every hook in settings and hook files and plugins: one JSON parser for Claude Code, Gemini, Cursor and Copilot; `.Kiro`: Kiro hook files, best effort)
  - `Permissions` (what each agent may do without asking, from settings files and guarding hooks) + `.Formats` (the JSON and TOML shapes)
  - `HookScript` (the script a hook runs)
  - `ItemAuthor` (who made a skill or plugin)
  - `ItemSearch` + `SearchQuery` (skill and plugin search: words, fields, ranking, highlights)
  - `AlertRules` (which alerts to send after a reading: the rules that apply to the app, muted hours and pause, once per key; `.Tree`: AND / OR groups and "for M minutes"; `.Texts`: the four default rules' texts and the generic one) + `AlertContext` (the readings and the windows a rule looks at) + `IAlertMeasure`, `AlertMeasures` (+ `.Pace`: used, overPace, fullIn, elapsed, untilReset, fullBeforeReset, forecastAtReset, fullAtShortPace) + `AlertRuleCheck` (limits on load: 20 rules, 3 levels, 8 conditions; `.Editor`: a copy to edit, why a rule cannot be saved, the tree tidied on save, `Put`: an all-apps rule given one app becomes a copy that replaces it there) + `AlertRules.Preview` (+ `AlertPreview`, `AlertNodeCheck`: the rule with a reading, every line and group, for the editor) + `AlertRuleMigration` (the old alert thresholds become the default rules) + `AlertRuleText` (a rule and the active hours in words) + `ContextAlerts` (the "instructions" rules: a project's instruction files at a share of an app's limit, after the projects' checks; one alert per project, once per chain and level)
  - `LimitHistory` (every reading appended to `cache/limits/YYYY-MM.jsonl`; the last 8 days are read, files kept as many days as the usage archive, the older `limit-history.json` moved in once; `.Daily`: the highest percent seen each day per app, for apps that keep no token counts) + `LimitPacing` (`LimitPace.cs`: weekly pace, 5-hour share, forecast)
  - `UsageArchive.cs`, `UsageArchive.Files.cs` (the counts of past days, kept in `~/.ai-stackprint/usage/YYYY-MM.jsonl`, one `{t, app, v}` per line: buckets, hours, sessions without the log path; `Save` replaces a day only with at least as many replies, days past `usageArchiveDays` are deleted, `Merge` adds the archive's days to a usage read (`UsageResult.Archived` lists them); `Apply` saves a read and merges, called by `UsageReport.Compute` (the Usage page, Models › Value) and the Usage card; `Ctx.Archive`; faded days in `DayBars`, faded session dots in `SessionDots` (`Kept`: no path); `Clear` moves the files to the bin, `ToJson`/`FromJson`/`WouldChange` in `UsageArchive.Transfer.cs` for export and import; `LimitHistory` keeps its files as many days as `usageArchiveDays`; the card is `UsageArchiveSection`, Settings › Usage archive)
  - `LimitResets.cs` (`LimitReset`: an unused limit reset and its expiry; `ResetPlan.Compute`: per reset, the weekly window it expires in and the percent a day that reaches the cap before it) + `LimitProviders.CodexResets.cs` (`CodexLimits.Resets`/`ParseResets`: Codex's list, read only) + `Limits.Resets.cs` (`LimitsService.ReadResets`: asked once per refresh, failures keep the last list)
  - `LimitProviders.Gemini` (Gemini CLI signed in with Google: quota from cloudcode-pa)
  - `LimitsService` + `LimitProviders` (live plan and limits; `ClaudeLimits` and `CodexLimits` each in their own file)
  - `LineIndex` (the byte of every 4,096th line of the open log: the lines around a match and the lines before a byte without reading from the start)
  - `LineLogs` (text logs, one line per event: time, level, message; an app's log source opts in with `"format": "text-log"`)
  - `LogFolderWatcher` (watches an app's log folders)
  - `LogParsers` (session logs → readable steps; one file per parser: `ClaudeSessionParser`, `CodexSessionParser`)
  - `LogParts` (a text log split into numbered or dated files, read as one log)
  - `LogReader` (finds and tails log files; `.Append`: the whole lines written after a byte, for reading a log in pieces)
  - `LogSearch` + `LogQuery` (words, phrases or a regex; role:/tool: in conversations; highlight spans)
  - `LogSummary`
  - `LogTrash` (deletes logs to Recycle Bin/Trash)
  - `LogWindow` (the part of a long log shown: 5 MB at whole lines, moved a quarter at a time; `.Read`: its steps with the files' own lines, or its raw text)
  - `MarkdownLite` (+ `MdSpan`; Markdown blocks and spans; `.Html`: HTML in Markdown → Markdown, `Plain` one-line descriptions)
  - `McpServers` (+ `.Plugins`: servers plugins add; MCP and LSP servers in every app's config files; `.Toml`: Codex config.toml)
  - `AppToolkit` (+ `ToolkitNode`, `ToolkitRibbon`, `ToolkitPlace`; data of the Dashboard "Apps" chart, `docs/plan-app-toolkit.md`: `From(items, servers, apps)` gives the app nodes (largest first, the 7th on folded into "Others"), the kind nodes (plugins, skills, commands, agents, servers; none with 0) a ribbon per app and kind, the level nodes (System, Local, Project, User) and a ribbon per kind and level (`Places`); a server used by several apps has a ribbon to each and counts once (and leaves to its level once), drawn by `FlowChart` in the Dashboard card "Apps", under the limits strip and above the by-app charts; no card when there is nothing to count)
  - `ModelCatalog` (+ `.Overrides`: your models.json, prices.json move; `.Edit`: the Models page's rows, save and reset of your values; `ModelInfo`: model, price, tier, table)
  - `MonotoneCurve` (+ `CurveSegment`; smooth lines that never overshoot: monotone cubic Bézier pieces; `Steps` thins repeated whole-percent readings)
  - `ModelCompare` (the six size and price axes of the Models radar: a percent from the worst to the best of all models, log scale, 100 % on a price only for free) + `ModelValue` (Models › Value: blended price, the least-squares line through score against log price, each model's gap from it) + `BenchmarkStore` (`cache/benchmarks.json`; which rows are a catalog model run at several efforts) + `BenchmarkCompare` (the Benchmarks radar axes) + `BenchmarkUpdate` (Artificial Analysis download with your key; see Rules in AGENTS.md)
  - `ModelDataUpdate` (downloads `default/models.json` from api.github.com into `cache/models.json`, valid copies only)
  - `ModelRetirement` (config files that pin a retiring model)
  - `Oklch` (OKLCH colors; checks the chart palette in `Theme`)
  - `PathUtil` (the home folder, replaceable in tests: see `docs/testing.md`)
  - `PerfLog` (perf.log rows of the `--perf` run and the report comparing the last two runs)
  - `PluginContents` (a plugin's commands and agents as rows of that plugin: default folders plus the paths its manifest names)
  - `PluginManager` (runs the app's plugin CLI)
  - `PluginManifests` (one reader for every manifest: plugin.json, gemini/qwen-extension.json, openclaw.plugin.json, MCP bundle manifest.json, package.json, plugin.yaml, extension.toml)
  - `PluginParts` (what a plugin adds: skills, commands, agents, hooks, MCP and LSP servers)
  - `PluginReaders` (per-format; `.More`: Codex, folders of manifests, VS Code-style extensions; `.Config`: OpenCode files and npm list, Goose extensions, enabled-plugins lists)
  - `ProjectChecks` (checks of a project's AI files; `.Config`: secrets, MCP servers, hooks and permissions in its config files, personal files git does not ignore; `.Shared`: AGENTS.md hints; `.Files`: ignore files, stale paths)
  - `ProjectStore` (`projects.json`: project folders, `~/` for home, each with its AI apps)
  - `ProjectApps` (a project's AI apps: its own or the `projectApps` setting; what belongs on its page; the apps offered when choosing)
  - `SafetyScan` (findings to review in skills and plugins)
  - `ScanCache` (scan-cache.json: per file the safety rules that matched and its hash, and per skill file its check's findings with a hash of its folder's listing, so a start reads only changed files)
  - `ProjectHealthCache` (`cache/project-health.json`: the projects' Health findings of the last run, shown at start until they are checked again)
  - `ScanSnapshot` (`cache/scan-result.json`: what the last scan found, shown at the next start while a scan checks it)
  - `ScanWatcher` (watches the folders and files the scan reads; calls back once changes stop)
  - `ScanDiff` (changes since the last scan: skills, plugins, commands, agents, config files, MCP servers) + `Fingerprint` (SHA-256 of a skill or plugin folder or an MCP server definition; only hashes are saved)
  - `Scanner` (generic, read-only; `.Skills`: skill folders; `.Parts`: command and agent folders)
  - `SessionAgents` (Claude Code's sub-agent files read with the session and merged by time; `.Around`: the steps around an earlier sub-agent, read in batches)
  - `SessionExport` (a session as Markdown or HTML; the files it changed)
  - `SessionTail` (a followed session: each file read on from where it was, only the new bytes parsed)
  - `SettingsStore` (`settings.json`: your changes over `default/settings.json`)
  - `SkillCheck` + `Health` (checks)
  - `SkillDoc` (front matter, links)
  - `SkillManager` (add/remove skills)
  - `StateStore` (`state.json`)
  - `StepIndex` (finds a step by its file and line: search results, bookmarks, errors)
  - `StepReferences` (what a step points at: model, skill, MCP server, files; the viewer links each)
  - `UpdateCheck` (latest GitHub release vs this version)
  - `UpdateChecker` (the daily check of apps, plugins and skills: runs the `IUpdateSource`s whose host is allowed, keeps `cache/updates.json`) + `UpdateSources` (`IUpdateSource`, `UpdateItem`, `UpdateStatus`, the source list) + `Versions` (semver-style comparison)
  - `MarketplaceUpdates` (the Claude Code plugin source: installed_plugins.json against the marketplace copy on this computer, no host)
  - `NpmUpdates` (the npm source: latest from registry.npmjs.org, installed from the global package or a versions folder) + `UpdateManager` (the update command, from the app's definition, run without a shell)
  - `UsageStats` (+ `UsageReport`: usage of every app with readable logs for a period; `UsageHours`: tokens by day and hour and the file as one session (`SessionSpan`), kept per file beside the buckets; `UsageMap`: the cost heatmap and a cell's sessions)
  - `VersionedJson` (format versions, upgrades, safe writes) + `JsonLayers` (defaults with changes on top, and the difference back)
  - `WidgetRows` (the usage widget's rows and lines, the tray tooltip and menu line)
  - `WidgetPlacement` (where the widget goes back after a screen change: anchored to the nearer side or the middle, the gap kept; which screen)
- `src/App/Ui`:
  - `AddAppDialog` (`.Find`: folder pick, look-up and save; laid out like an apps.json entry: name, category, config folder, then a section per list with a row per path, level and type; rows filled in from the folder)
  - `AlertHoursPick` (active hours: any time / only / not between two times, on chosen days; Settings › Alerts and the rule dialog)
  - `AlertPopup` (our own alert window where there is no system notifier)
  - `AlertsSection` (Settings › Alerts: Send alerts, Pause, active hours; the Rules card with a row per rule, Add rule, Edit, Delete, Restore the default rules)
  - `AppActions`
  - `AppCategories` (the kinds of app in one order, for the Category help and the Add an app dialog)
  - `AppDetailView` (`.Usage`: Usage › app, only limits and usage; `.Configs`: the app page's Instructions & settings with search, Level and Project filters; + `UsageCard`, `LimitsView` (`.Consent`: reset times, consent dialog, settings; `.Pace`: the weekly pace on Usage › app; `.Resets`: the Limit resets card under Plan & limits), `PaceChart` (the pace chart: use, even pace, 5-hour pace, forecast; `.Short`: the weekly view's 5-hour band and line; `.Weekly`: the 5-hour view's weekly pace and "Weekly reset" line; `.Hover`: the box under the pointer), `ResetChart` (the limit resets chart: the weekly scale, longer to the right, scrolled sideways; use, weekly pace per week, a line with date and time at each expiry, a pace to each expiry with 2+ resets), `UseLine` (the smooth use line both charts draw))
  - `AppearanceSection`
  - `AppHost` (the running app: settings, projects, live limits, the main window made when first opened, tray, widget; `.Alerts`: alerts after each reading, pause; `AppLifetime`: `IAppLifetime` wraps Avalonia's lifetime, so tests can fake it)
  - `AppsView` (`.Filters`: its fields on the filter tool bar: Status and Category, Group by Category and Status)
  - `BenchmarksSection` (Settings › Benchmarks: switch, API key, Refresh now)
  - `Busy` (the loading icon; `Busy.Into` fades the result in)
  - `CodeView` (the only AvaloniaEdit user; `.Flash`: the fading tint; `.Mark`: a tint that stays, from an offset to the end; `.Scroll`: lines and scrolling)
  - `ColorSettings`
  - `CommandPalette` (Ctrl+K)
  - `ConfigPanel`
  - `ContextSection.View` (By app / By file tabs and the App filter menu)
  - `ContextSection.Preview` (the clicked file: rendered, or as text with the part past the limit tinted `ErrorTint`)
  - `ContextSection.Bar` (the size bar split by file in load order, the limit mark, the part past it; the # column)
  - `ContextSection.How` ("How <app> reads" beside an app's files, from `ContextHow`)
  - `ContextSection.Start` (where the session starts: the project folder or a folder below it)
  - `CopyableText` (selectable, copyable text; not inside buttons or rows)
  - `CrashNotice` (after a crash: report, open crash.log)
  - `CreditsSection` (Settings › Credits)
  - `Ctx`
  - `DashboardView` (+ `.Loading`: the first-scan page: title, buttons and one loading block; `.Plugins`: what plugins add, top keywords; `.Tiles`: bars, recent items, tiles; `.Toolkit`: the "Apps" chart, on the page without a card; `FlowChart` (+ `.Layout`: the three columns and the ribbons between them; `.Paint`: drawing; `.Fade`: the fade at a ribbon's kind end, one upright gradient per ribbon): its ribbon chart, apps → kinds → levels (hover a ribbon or a kind, tip, click opens that kind's list for that app or at that level); `PieChart`: animated donut; `RadarChart`: six-axis radar for the Models comparison)
  - `UsageView.Heat` ("Where it went": cost per project per day as a heatmap; a cell lists that day's sessions, a row opens one in the log viewer)
  - `SessionDots` ("Every session" on the Logs page: a dot per session by weekday, by minutes in use or tokens; `LogsView.Sessions` is its card)
  - `ReadingsCard` (Usage page and Usage › app of Cursor, Gemini CLI, Copilot: the highest percent of the limits seen each day, from the saved limit readings)
  - `WorkHours` ("When you work" on the Usage page: seven small smooth hour-of-day lines, one per weekday, on one scale)
  - `DayBars` (per-day stacked bars shared by the Usage card and page, with a value axis and grid lines from `AxisScale`)
  - `Dialogs.Chrome` (a dialog window's size around its card and shadow) + `Dialogs.HookEvents` (the hook events diagram in a dialog)
  - `Dialogs` (+ `.Model`: edit or add one model; `.Transfer`: export choices and import preview)
  - `DotsLoader` (the loading icon drawn by `Busy`)
  - `FilterBar` (the filter tool bar of a list page: search, a `FilterMenu` per field with counts, Group by, Reset, and the line listing what is on; laid out by `ToolbarPanel`: one row, or the search on its own row when narrow)
  - `FilterChip` (a chip that shows or hides something)
  - `Fire` (runs work nobody awaits: no `async void`; a failure still reaches the crash handler)
  - `FontSetting` (+ `.Fields`: the reusable font setting row: parent, family, size, weight)
  - `HeaderHelp` (the ⓘ pop-ups of the Category, Invoked by and Event column headers; one short line per item)
  - `HealthView`
  - `HoldsCell` (a config file's "Holds" cell; servers and hooks link to their page)
  - `HookFlow` + `HookFlow.Parts` (the Event dialog: the hook events of one app as a lifecycle diagram, an app picker, a "yours" label on events the user has hooks for) and `HookFlows` (the data: each app's events, from its own docs)
  - `HooksView` (Hooks page)
  - `PermissionsView` (Permissions page)
  - `Icons`
  - `InfoFlyout` (an ⓘ pop-up's content)
  - `PageIntro` (a page's explanation: one line plus an ⓘ with a short paragraph per topic; Health, Servers, Hooks, Permissions, Models)
  - `Levels` (order + explanations)
  - `LibraryView` (plugins, skills, commands and agents pages) + `ItemBrowser` (list, filters, bottom panel; `.Panel`: showing and closing the panel, rows, actions) + `DetailPanel` (`.Sections`: contents, findings, app link) + `FileView`
  - `LimitsTimer` (asks for limits every 20 s, with or without the window)
  - `LimitsView.Tray` (Settings › Tray: the tray switches)
  - `LoginItem` (start in the tray at login: Run key, LaunchAgent, autostart file)
  - `LogSummaryCard`
  - `LogsView` (+ `.Files`: the Files list, opening a file, deleting; `.Watch`: folder watching; `.Refresh`: loading, reloading and releasing the file list)
  - `LogViewer.Bookmarks` (the Bookmarks button), `LogViewer.Search` (next and previous result), `LogViewer.SessionSearch` (Conversation and Compact search the whole session file)
  - `LogViewer`:
    - `.Modes`: the Raw / Conversation / Compact switch
    - `.Place`: keep the place when the view switches
    - `.Refresh`: reload, release, render
    - `.Window`: the window of a long log moved as you scroll (steps and raw text)
    - `.Follow`: a grown file read in the background, new steps added at the end, new matches added to the results
    - `.AllFiles`, `.Agents` (earlier sub-agents: the window around them): search across the app's log files
    - `.Results`: the results panel, built 100 rows at a time
    - `.Export`: session to Markdown or HTML
  - `MainWindow`:
    - nav + routing
    - `.Actions`: refresh, rescan, add app
    - `.Projects`: add, remove and relocate project folders, a missing folder greyed in the menu with a bin
    - `.Nav`: history, shortcuts, the link to the limits timer
    - `.Tray`: × hides the window in the tray, opening it again
    - `.TitleBar`: custom title bar: menu toggle, name, back/forward, search in the middle, theme switch; F11 full screen
    - `.Perf`: the `--perf` run, see Performance
    - `.PerfLogs`: its largest-session steps and peak memory
    - `.Route`: the nav buttons, page routing, opening an item
    - `.Scan`: the scan; a start shows the last scan at once and checks it after (`ScanSnapshot`)
    - `.Watch`: scans again when files the scan reads change (`ScanWatcher`), only while the window shows
    - `.Settings`: the side menu while Settings is open: Back to app, subpages, About
  - `McpView` (Servers page: MCP and LSP)
  - `MemoryTrim` (debounced GC after a page or the last code view closes)
  - `ModelsView.Benchmarks` (the Benchmarks radar of the Models page)
  - `ModelsView.Value` (the Value tab of the Models page: card, side lists, the models in your logs)
  - `ValueChart` (Models › Value: price against score scatter with the trend line, used rings, tip, click opens the Catalog)
  - `ModelsView` (Models page: model data with your changes)
  - `Motion` (enter and leave motions: pop-ups, dialogs, the command palette, toasts, the detail panel; `.Parts`: hover colors, the selection fill gliding, stepped numbers, group chevrons; `.Charts`: bars growing, tiles counting up; `.Scroll`: a removed row closing up, smooth scrolling to a near step; off with Settings › Appearance › Animations and in tests)
  - `Notifier` (`INotifier`; `.Windows`: toast XML, the app id and `aistackprint:` link in HKCU; `.WinRt`: the toast through WinRT COM calls)
  - `ProjectView` (tabs: Overview, Instructions, Skills, Commands and agents, Files, Servers and hooks; `.Limits`: Overview's Instructions card; + `ContextSection`, `ProjectChecksSection` (findings, or the servers and hooks), `AiFoldersSection` (`Folders`, `Parts`), `ClaudeSettingsSection`; `ContextSection.Matrix`: by-file view)
  - `AppChecklist` (check boxes of AI apps with their logos, the last one stays on: a project's apps)
  - `Dialogs.ProjectApps` (which AI apps work in a project: when adding it, and Change on its page)
  - `ProjectAppsSection` (Settings › Projects: the AI apps a new project starts with)
  - `ReadableLog.Content` (text the app injected around a message, collapsed)
  - `ReadableLog`:
    - `.Window`: only the steps near the view are built, far ones dropped, the edges of a part
    - `.Scroll`: building on scroll, asking for the part before or after, keeping the top step in place
    - `.Reveal`: going to a step and tinting it
    - `.Summary`: header, step and message cards
    - `.Bookmark`: the popup's Bookmark and note controls
    - `.Result`: a tool result card, red when it failed
    - `.Compact`: one line per step and the detail popup
    - `.Copy`: a card's Copy button
    - `.Usage`: tokens and cost under a reply
    - `.Graph`: a step's row of the graph (main line and sub-agent branches) (`AgentGraphCell` draws it)
    - `.Ansi`: ANSI colors
    - `.Lines`: text-log rows
    - `.Follow`: a followed session's new steps added at the end
  - `Reveal` (fade-in)
  - `RuleDialog` (Add rule / Edit rule on a copy: name, For, hours, once per, note, sound; `.Conditions`: the AND / OR filter builder; `.Events`: "resets" and "instruction files reach" as the only line; `.Preview`: the rule with an app's last reading, a mark per line and group, Send a test)
  - `SearchHelp` (the ⓘ button explaining the skill and plugin search)
  - `SettingsView` (one subpage each: Alerts, App visibility, Appearance, Usage limits, Tray, Updates, Benchmarks, Export and import, About)
  - `SingleInstance` (one copy per user: a mutex or lock file, and a pipe for `show`, `show <page>`, `pause`)
  - `SkillFilter` (the skill, plugin and command fields of a `FilterBar` and the grouped rows)
  - `ProjectField` (the Project filter menu of the Skills, Plugins, Commands, Agents, Servers and Hooks pages: each project folder and "No project")
  - `SourceCell` ("from plugin X" link above a file path, for servers and hooks)
  - `StepContext` (one open file: its bookmarks and the links from a step)
  - `Table` (`.Build`: building the table; `Scrollable` keeps a table as wide as its scroll viewer, so star columns do not push the last ones off the card)
  - `Theme` (colors + fonts; `.Keys`: the color keys and Fluent palette; `.Inputs`: one height for text boxes, drop-downs, check boxes and radios, text gaps from the font's line height)
  - `Toast`
  - `Tokens` (sizes, spacing, radii, type, motion durations: see `docs/design-system.md`)
  - `TransferSection` (Settings › Export and import)
  - `TrayHost` (tray icon, tooltip, menu)
  - `TrayIconArt` (the ring bitmap, menu icons, the taskbar's theme)
  - `TrayNotice` ("Still running in the tray" pop-up, when system notifications are off)
  - `WidgetCard` (the card of the widget's settings and the tray menu's Settings, drawn like the widget: its padding, corner, text sizes and small ×)
  - `TraySettingsWindow` (the tray menu's Settings: `TraySettings.Tray` near the tray, not the main window)
  - `TraySettings` (`Tray`: Keep running in the tray and Start at login, in Settings › Tray and `TraySettingsWindow`; `Widget`: the widget's gear, its app and window switches scroll after `WidgetLines`)
  - `UpdateView` (Settings › Updates, new-version notice; `.ModelData`: data in use, last check, Check model data now)
  - `UsageView` (Usage page: all apps)
  - `UsageWidget` (+ `.Rows`: blocks, rows and `WidgetBar`; `.Settings`: the gear's pop-up), `WidgetLook` (the widget's own theme, background and text colors, set as resources on its window, and their settings)
  - `W.Inputs` (text boxes, buttons, the destructive button) + `W.Stepper` ([− value +] number box)
  - `W` (widget helpers; `.Cards`: cards, tiles, dots, icons; `.Choices`: pause box, check boxes, radios; `.Hover`: a row's hover color; `.Keys`: a clickable row, card, chip or link as a tab stop (Enter or Space clicks, a focus ring); `.Filters`: `Segmented` and `FilterMenu`, a filter drop-down of check boxes)
- `tools/ModelData`: builds `default/models.json` from LiteLLM (`Generator`, `Checks`, `Writer`: stable layout; `Program`: arguments, report); tests in `tests/ModelData.Tests`.

## Data folder
`~/.ai-stackprint` on every OS (`DataFolder`): `settings.json`, `state.json`, `projects.json`, `apps.json`, `models.json` (your model changes; an older `prices.json` is moved into it on start and kept in `backups/`) at the top; `cache/` (scan-cache.json, last-scan.json, models.json: downloaded model data, `limits/YYYY-MM.jsonl`: every limit reading, app-icon.png: the icon Windows toasts show), `app.lock` (one copy per user, outside Windows), `logs/` (crash.log, crash.seen, perf.log, perf-report.txt), `backups/configs/` (config files before a save) and `backups/skills/` (removed skills). `Program.Main` calls `DataFolder.Prepare` first: files of an older version (`%APPDATA%/AiStackprint`, or `~/.config/AiStackprint` on macOS and Linux; `AiProfiler` before that) are copied to their place and deleted, never over a file that is already there; the old folder keeps `MOVED.txt` listing anything left. Files that could not be copied stay and are tried again next start (a toast says so).
- Versions and defaults (`VersionedJson`, `JsonLayers`): each file has `"version"` (missing = 1). An older one is copied to `backups/<name>.v<n>.json`, upgraded one step at a time and written back; a newer one is read but never written (a toast says changes are not saved); a file that is not JSON is copied to `backups/<name>.broken.json` and the defaults are used. Writes go to a `.tmp` file, then replace the old one. `settings.json` holds only what differs from the built-in `default/settings.json` (every setting, its default and what it means; `SettingsStore.Defaults()`), and keeps keys this version does not know (`Settings.Extra`). `state.json` (`StateStore`, `UiState`): panel height, last update check, dismissed update; an older settings.json's values for these move there on load.

## Model data
- `default/models.json` (embedded in Core; schema `default/models.schema.json`): context window, max output, prices in USD per 1M tokens, long-context tiers (`above`), multipliers (`fast`, `us`), web search price, retirement date and successor, per model. A missing value is unknown, not free.
- Generated by `tools/ModelData` from LiteLLM's `model_prices_and_context_window.json` (MIT): chat models with text output from anthropic, openai, gemini, xai, deepseek and mistral; the provider prefix removed (`gemini/x` → `x`); dated copies with the same numbers dropped; one model per block, small objects on one line, so a weekly diff shows what changed. Checks (fail the run): schema fields and values, each provider present, at least 80% of the current count, at most 500 KB. Price changes over 10× are listed in the PR. The same models give the same file (date and commit kept), so an unchanged week opens no PR.
- `.github/workflows/models.yml`: Sundays 12:00 UTC and on demand; LiteLLM's latest commit for the file, downloaded at that commit; retries after 15, 45 and 90 minutes; on a change, force-pushes `bot/models-update` and opens or updates its PR. The repository must allow GitHub Actions to create pull requests (Settings › Actions › General).
- `ModelCatalog` (app): the built-in data, or `cache/models.json` when its `updated` is later (downloaded by `ModelDataUpdate` when Settings › Updates is on: at most daily with the update check, raw file with `If-None-Match`, 10 s timeout; version 1, a date and models with a provider, at most 2 MB, or it is not saved; the result and ETag are kept in `state.json`; the Usage page notes data over 60 days old), then your `models.json` field by field (`JsonLayers.Merge`; new keys are your models). `For` (priced), `Info` (any, for sizes) and `PricedAs` use the longest key the logged name contains, once per name and table. Files are checked for changes at most every 2 seconds.
- Models page (`ModelsView`, route `Models` or `Models:<name>`): two tabs, Catalog (the default; remembered in `state.json` as `ModelsTab`) and Compare (`ModelsView.Compare`: four type-ahead boxes, slots saved in `ComparedModels`, then a facts table with the best values marked, the radar and the Benchmarks card; a Catalog row's compare button fills the first free slot). Catalog: every model of the data and every one you added, with a provider filter and search; your values in the accent color (the data's value in the tooltip). Edit (`Dialogs.Model`) shows the values in use; a value equal to the data's, or empty, is not written, so models.json keeps only your differences (`ModelCatalog.Save`); a per-field Reset puts the data's value back, a row's Reset drops all your changes (or removes a model you added). The Usage page's model rows ("priced as …", "no price") and Add price open it with that model searched, or the Add dialog when the data has none.

## Levels
- System: managed or machine-wide folders (`level: "System"`, usually with `os`)
- User: folders under the home directory
- Project and Local: entries with that `level` (`skills`, `configs`, `commands`, `agents`, `plugins`, `logs`), resolved against each folder added in the UI

## Extension points
| Need | Change |
|---|---|
| New app or orchestrator | JSON entry, or "Add app" in the UI |
| New command or agent folder | a `commands` or `agents` entry |
| New skill layout | `SkillSource.Layout` value handled in `Scanner.ReadRoot` |
| New plugin manifest | a `plugins` entry with an existing format (`folders` + `manifests`), or an `IPluginReader` implementation + register |
| New screen | class in `src/App/Ui`, add a nav button in `MainWindow` |
| New MCP config file | a `configs` entry (`kind: "mcp"` or `"settings"`); a new JSON key for servers goes in `McpServers` |
| New hook file | a `configs` entry (`kind: "hooks"`, a file or a folder of them; settings files are read for a `hooks` key too); a new shape goes in `Hooks.Parse` or a reader beside `Hooks.Kiro` |

## Screens
- Dashboard, Apps (list), app page (`App:<id>`), Plugins, Skills, MCP servers (`Mcp`), project page (`Project:<path>`), Health, Settings. `MainWindow.Go` routes and keeps back/forward history (Alt+←/→, mouse back/forward, and ← → buttons in the custom title bar, after the app name; F11 toggles full screen, no maximize button); views get a `Ctx`. The top bar shows where you are (the list part is clickable) and Search (Ctrl+K: pages, apps, projects, skills, plugins, actions). F5 rescans (on the Logs page: re-reads the files); Esc closes the bottom panel.
- Lists are flat tables (`Table.Build`), not trees.
- Project page: "Loaded into context" (below), Checks (below), the instruction/settings files, and the skills that apply in the project (that project's own rows + every User/System row) in the same list as the Skills page.
- Dashboard: tiles (apps, plugins, skills, health warnings) open their page; Plan & limits; plugins and skills by app (stacked by level) and by author (top 10 + Other; plugin manifest author, else SKILL.md `author`/`metadata.author`, else the marketplace; skills with none are "Local"); a bar opens the list filtered to it. "Changed since …" lists skills, plugins and config files added, removed or edited since the scan before (`ScanDiff`, saved as `cache/last-scan.json` in the data folder).
- Apps page: search, Status (All / Installed / Not found), category check boxes, Group by Category with collapsible headings (Expand all / Collapse all).

## Skills and Plugins pages
- `ItemBrowser`: full-width list (name, app link, level, invoked by or version, full path wrapped with the name part emphasized, row icons: open folder, copy path, remove). Search (`ItemSearch`, 150 ms after the last key): every word must match; name:, desc:, author:, keyword:/tag:, path: search one field (quoted: the whole value); ranked name, keywords, author, description, path; matches highlighted in name and description. One instance per page, so search, filters and selection are kept.
- Clicking a row opens `DetailPanel` at the bottom (drag the splitter to resize, the height is saved; double-click it to maximize; Esc or × closes). Left: description, app (link), invoked by, from, plugin, author, the other front matter, size (characters, ≈tokens, lines), checks. Right: Content (SKILL.md or a plugin's README rendered by `MarkdownView.Document`, or Source) and Files. Links to files inside the folder open in the panel with Back; folders open Files; web links open the browser; a link that leaves the folder asks, then opens that place in the file manager.
- Plugins: every app's plugins and extensions (Claude Code and Codex plugins, Gemini/Qwen extensions, Copilot CLI and Cursor plugins, Claude Desktop extensions, OpenCode plugins, Goose extensions, editor extensions, OpenClaw, Hermes, Zed, Factory). An app's `plugins` list names each place and its format (`PluginSource`); the level column shows its label (Extensions, npm). Version shown as is ("2.5.1"); the manifest gives description, author and keywords; "Contains" lists skills, commands and agents and flags hooks and MCP servers (they run programs). Disabled ones show "disabled". Add and Remove only where the app has `pluginCommands` (Claude Code).
- Commands and Agents (routes `Command` and `Agent`, `LibraryView` kind "Command" / "Agent"): one page each. Rows are standalone (an app's `commands` and `agents` folders) or from a plugin (`PluginContents`: commands/ and agents/ plus the paths the manifest's "commands" and "agents" name, inside the plugin only; Source "App · plugin", `Plugin` set). The filter tool bar has App and Level.
- Descriptions (skills, plugins) are one line of plain text (`MarkdownLite.Plain`): HTML and Markdown marks removed, entities decoded, YAML block descriptions read whole. Markdown files (`MarkdownView.Document`) turn their HTML into Markdown first (`MarkdownLite.FromHtml`: headings, bold/italic, links, images as alt text, lists, details/summary, tables, `<pre>`/`<code>`; comments, scripts and styles dropped; code fences and spans untouched; only known HTML tag names removed).

## Context per project (`ContextBudget`, `ContextSection`)
- One `IContextRule` per app (`context` in default/apps.json). Each returns the files the app reads in a project, in load order, with when they load (at launch, imported, on demand, matching files, agent decides, when mentioned, ignored), size and notes; `Start in…` picks the folder a session starts in.
- Claude Code: CLAUDE.md / .claude/CLAUDE.md / CLAUDE.local.md from the start folder and every folder above, user file and rules, managed policy, @imports (four hops; code spans, fences and quotes skipped; missing, repeated, too deep and outside-the-project imports reported), auto memory (first 200 lines or 25 KB), `.claude/rules` with `paths:` for matching files only, CLAUDE.md in sub-folders on demand. Warns above 40,000 characters.
- Codex: global AGENTS.override.md / AGENTS.md (not counted), then one file per folder from the git root to the start folder (override, AGENTS.md, `project_doc_fallback_filenames`), cut at `project_doc_max_bytes` (32 KiB default, from config.toml) — reported, since Codex cuts silently.
- Gemini CLI (context.fileName, @imports, sub-folders on demand), Copilot (copilot-instructions.md, nearest AGENTS.md, `.instructions.md` by `applyTo`), Cursor (.mdc by alwaysApply/globs/description; plain .md in .cursor/rules is ignored; 500-line guideline). No limit is shown where none is documented.
- Windsurf / Devin Desktop (global_rules.md; .devin/rules and .windsurf/rules by `trigger`; AGENTS.md, AGENTS.local.md, AGENT.md down to the start folder), Kiro (~/.kiro/steering and .kiro/steering by `inclusion`; AGENTS.md), Qwen Code (QWEN.md or `context.fileName` from ~/.qwen to the start folder, .qwen/QWEN.local.md, AGENTS.md), OpenCode (~/.config/opencode/AGENTS.md else ~/.claude/CLAUDE.md; the first AGENTS.md, else CLAUDE.md, going up; `instructions` paths and globs in opencode.json; web addresses noted, not read).
- How full a limit is: `ContextReport.Wanted` (cut files at full size, so a chain Codex cuts reads as over), `ContextUse` (+ `ContextLevel`: Fine, Near from 80 %, Over past the limit) per project, app and start folder, from `ProjectChecks.Run` (`ProjectCheck.Uses`), kept in `AppState.ContextUses` for the apps each project uses; `ContextReport.OverFrom` and `CharOffset` find where in a file the limit is passed (UTF-8 bytes for Codex).
- Rule files that load only for matching files keep their patterns (`ContextFile.Patterns`, read with `Glob.Split`) so checks can test them.

- Window share: each app's header adds " · 0.4% of claude-opus-5-5's 1M window" for its launch tokens, with the model it used last (`UsageStats.LastModel`) and the model data's window; nothing when either is unknown.
## Project checks (`ProjectChecks`, `ProjectChecksSection`)
- Runs every context rule for the project, then: conditional rules whose patterns match no project file ("never loads"; `ProjectFiles.List` skips .git, node_modules, bin, obj and other build folders; skipped when the list is cut at 20,000 files); text an app loads twice at launch (two always/imported files sharing at least 8 lines of 12+ characters, or half the smaller file); empty instruction files; Markdown links to missing files (code skipped).
- Project and Local config files the apps define (`.mcp.json`, `.vscode/mcp.json`, `.claude/settings*.json`, `opencode.json`, …): invalid JSON; secret-looking values (known token shapes, or long values under key/token/secret/password names that are not `${VAR}`/`{env:…}` references or placeholders) reported by JSON path, never by value (info in personal Local files); `defaultMode: bypassPermissions`; `Bash`/`Bash(*)` allow rules.
- "MCP servers and hooks": every server (command + args, or URL) and hook command the config files start, with secret flags and values shown as `•••`; notes: not pinned (npx/uvx/bunx/pnpm dlx/docker run without a version, or `@latest`), env names, disabled.
- Personal files the apps read (Local config files such as `.claude/settings.local.json`, and `*.local.*` instruction files: CLAUDE.local.md, AGENTS.local.md, QWEN.local.md) that git does not ignore (`GitIgnore`: global excludes file, `.git/info/exclude`, `.gitignore` in each folder; last match wins, `!` takes back, `dir/` folders only, nothing comes back out of an ignored folder; files git already tracks are not looked up). Only in a git repository.
- Hooks that run a script (`HookScript`: skips runners such as bash, node, python, `uv run`, `pwsh -File`; fills `$CLAUDE_PROJECT_DIR` and `~`; skips anything with other variables) warn when the script does not exist.
- Shared files (`ProjectChecks.Shared`, info): CLAUDE.md, GEMINI.md or QWEN.md next to an AGENTS.md they never mention (suggests an `@AGENTS.md` line); apps with a context rule that read no file here while others do (one finding, naming the file each reads).
- Ignore files (config `kind: "ignore"`: `.cursorignore`, `.cursorindexingignore`, `.geminiignore`, `.codeiumignore`, `.continueignore`): `GitIgnore.Apply` counts the project files each hides (a table in the Checks card) and reports patterns that match nothing (info). Skipped when the file list is cut.
- Stale paths (info, `ProjectChecks.Paths`): code spans in instruction `.md` files that look like relative paths (a `/`, or a bare file name with a known lowercase ending) and exist neither from the project root nor the file's folder nor anywhere in the project; up to 5 per file. Fenced blocks, URLs, globs, placeholders (`path/to`), build folders and `Class.Member` look-alikes are skipped.

## AI folders and Claude Code settings (`AiFolders`, `ClaudeSettings`)
- `AiFolders.List`: the hidden top folders (`.claude`, `.cursor`, `.github` …) taken from the app definitions' project paths, only those that exist; apps that use each, what the scan found inside (commands, agents, skills, settings …), file count (stops at 2,000) and size. Shown with the project's commands and agents (user level included) on the project page.
- "Loaded into context" has a "By file" view (one row per file, one column per app, the short load mode in each cell) built from the reports already read.
- `ClaudeSettings.Read`: Claude Code's settings files in precedence order (System, Local, Project, User). Permission rules with notes (denied at another level, set to ask elsewhere, set at several levels); single settings (`defaultMode`, `model`, `enableAllProjectMcpServers`) with the winning level and what it overrides; list settings per level (directories, enabled and disabled MCP servers); `env` as names only; secret-looking values hidden.

- `ProjectChecks.ForHealth` adds the findings of every added project to Health (area Projects; a row opens the project page).

## Servers page: MCP and LSP (`McpServers`, `McpView`)
- Read with each scan from the scan's settings and MCP config files (every level, every project): `mcpServers` (Claude Code and Desktop, Cursor, Gemini, Qwen, Kiro, Windsurf, Copilot CLI, Roo), `servers` (VS Code), `mcp` (OpenCode), `context_servers` (Zed, also its older `command: { path, args, env }`), `projects.<path>.mcpServers` in `~/.claude.json` (Claude Code's local scope: level Local with that project), and Codex `[mcp_servers.*]` tables in config.toml (`McpServers.Toml`: strings, arrays over several lines, inline tables, booleans). YAML files (Goose, Continue) are not read; Goose extensions are on the Plugins page.
- Plugins (`McpServers.FromPlugins`, `.Plugins`): each plugin folder's `.mcp.json` and `.lsp.json` (`{ "mcpServers": … }` or the map itself), its manifest's `mcpServers` and `lspServers` (inline or paths inside the plugin), and an MCP bundle's `server.mcp_config`; rows carry `Plugin` and the plugin's app, level and project, and "plugin disabled" when it is off. Placeholders such as `${CLAUDE_PLUGIN_ROOT}` are shown as written. An `lsp` key in a config file (OpenCode, best effort) lists language servers.
- `McpServer.Kind`: "MCP" (tools for the model) or "LSP" (code intelligence for the agent). The filter tool bar has App, Level, Type (MCP, LSP) and Status (OK, Warning); a Type column; Source is "from plugin X" (opens the plugin, `SourceCell`) above the file.
- Each row: name, app, level (with project), what runs (command line, or the address of a remote server), note, file. Secret-looking arguments, `key=` values and long random-looking runs in addresses show as `•••`. Notes: not pinned, key in plain text (env/headers values, arguments after `--token`-style flags, keys in the address), env names (first 4), disabled. Warnings (not pinned or a key in plain text) can be shown alone; a search box narrows the list.
- `~/.claude.json` is listed as a Claude Code config file with `appWritten`: Claude Code saves it on its own, so "Changed since" lists it only when added or removed.

## Hooks page (`Hooks`, `HooksView`)
- Read with each scan from every settings file (a top-level `hooks` key) and hook file (config `kind: "hooks"`, a file or a folder of `*.json` and `*.kiro.hook`) at every level, and from plugins (`hooks/hooks.json`, the manifest's `hooks`: paths inside the plugin or the hooks inline).
- One parser walks `hooks → event → [ … ]`, carrying `matcher` down into nested `hooks` arrays: Claude Code and Gemini CLI (`{ Event: [{ matcher, hooks: [{ type, command | prompt }] }] }`), Cursor (`.cursor/hooks.json`, `~/.cursor/hooks.json`: `{ version, hooks: { event: [{ command }] } }`), Copilot (`.github/hooks/*.json`, `~/.copilot/hooks`: `bash` and `powershell` variants, the one this system runs is shown). Kiro (`.kiro/hooks`: `.kiro.hook` with `when`/`then`, or the newer `.json` with `trigger`/`action`) is read best effort: its format changed in 1.0.
- Each row: event, matcher ("Every" when none or `*`), app, level, what runs (masked like servers) or the prompt's first line, note, source ("from plugin X" or the file). Relative scripts start from the project, a user hook file's own folder (Cursor runs `~/.cursor/hooks.json` there) or home; `${CLAUDE_PLUGIN_ROOT}` is filled for the check and shown as written. Warnings: a script that does not exist (`HookScript`), or download-and-run in one step (the `SafetyScan` rule); "disabled" and "plugin disabled" are noted.
- `ProjectChecks` uses the same parser for the project's settings and hook files (programs table and missing-script findings).

## Permissions page (`Permissions`, `PermissionsView`)
- Read with each scan from every settings file (any level, any project) by the keys it has, not by app: `permissions` (Claude Code, Cursor CLI: `allow` / `ask` / `deny`, `defaultMode`, `disableBypassPermissionsMode`) and the `sandbox` block; `permission` (OpenCode: `"allow"` for all, tool → action, or tool → { pattern → action }); `tools.allowed` / `exclude` / `autoAccept` / `approvalMode`, `general.defaultApprovalMode`, `security.disableYoloMode` and the older top-level `allowedTools`, `excludeTools`, `autoAccept` (Gemini CLI, Qwen Code); `agent.always_allow_tool_actions` (Zed); Codex `config.toml` (`approval_policy`, `sandbox_mode` at the top or in `[profiles.*]`, `[sandbox_workspace_write] network_access`). Gemini, Qwen, OpenCode and Zed are best effort.
- Guarding hooks come from the scan's hooks (`Hooks`): events that run before a tool or a permission prompt and can block it (`PreToolUse`, `PermissionRequest`, `BeforeTool`, `beforeShellExecution`, `beforeMCPExecution`, `beforeReadFile`, `preToolUse`).
- Kind: Mode, Allow, Ask, Deny, Sandbox, Hook. Risk: Warning (anything runs without asking: bypass or YOLO mode, an unrestricted shell allow rule, `approval_policy = "never"`, `danger-full-access`, Zed's always-allow; a hook with a missing script), Information (some things run without asking: accept-edits, auto-accept, sandboxed shell auto-allowed, network in the sandbox), None. Rules are masked like servers (`ConfigJson.Mask`).
- Page: totals (apps that run something without asking, allow rules, deny rules, guarding hooks), the tool bar (search, App, Level, Project, Kind, Risk: drop-down check lists), then one card per app: risk mark, kind, rule with its note, level, file, open.

## Health (`Health`, `SkillCheck`)
- Each SKILL.md against agentskills.io: front matter present and closed, name 1–64 lowercase/hyphens and same as its folder, description 1–1,024, compatibility ≤ 500, body under 500 lines, links broken or leaving the folder, references that link on further.
- Claude Code's skill list: names + descriptions of skills the agent can load, against 1% of the context window of the model Claude Code used last (`UsageStats.LastModel`: the last model named in the final 256 KB of its newest log, found beside the scan), at about 4 characters per token (`SkillCheck.ClaudeListingBudget`; 8,000 characters, its documented fallback and 1% of a 200K window, when the model is unknown). Same skill name at several levels; plugins whose folder is missing, installed in several scopes, or with hooks / MCP servers. Projects: the context and project checks of every added project. Computed in the background after each scan; the nav shows no count.
  - A skill's findings are kept in scan-cache.json (`ScanCache.Skill`) by the file's stamp and a hash of its folder's listing (names, sizes, times: links and nested references depend on the other files), so a start checks only skills whose file or folder changed. The whole-scan checks (skill-list budget, same name at several levels, plugins) run each time; they read no skill file.
  - The projects' checks run after the dashboard shows; until then the last run's results (`ProjectHealthCache`) are shown, so they are there at once.
- Safety (`SafetyScan`, area "Safety"): findings to review in skill folders (SKILL.md's folder; a flat skill file alone) and agent plugin folders (plugins that add skills, commands, agents, hooks or servers; editor extensions are skipped).
  - Text files up to 512 KB each and 4 MB per item, at most 300 files.
  - Rules: hidden Unicode (zero-width, direction control, tag characters; a leading BOM is fine), text that tells the agent to ignore earlier instructions or hide things from the user (prose files), download-and-run (`curl|sh`, `iwr|iex`, `DownloadString`, `-EncodedCommand`) as warnings; 200+ character encoded blocks (not embedded images), bare-IP and paste-site links, credential file names as information; a plugin's `hooks/hooks.json` that runs a script the plugin lacks (warning).
  - Offline: nothing is run or fetched, and no finding does not mean safe.
  - Results are cached per file by (path, size, modified time) and kept between runs in scan-cache.json (`ScanCache`, shared with the change fingerprints and skill checks: paths, sizes, times, rule ids, hashes and skill-check findings, never content), so a start reads only files that changed; a file with a line over 5,000 characters (minified) skips the text rules.
- Config files (`ConfigChecks`, area "Config files"): your User and System settings and MCP files that are JSON (TOML and YAML are not checked; files the app rewrites on its own are skipped): invalid JSON, secrets in plain text (information), `bypassPermissions` and `Bash(*)`, hooks that run a missing script. Values are never shown.
- Models (`ModelRetirement`, area "Models"): config files at any level (JSON and TOML) that pin a model retiring within a year: "Pins claude-sonnet-4-5, which retires 2026-11-30; use claude-sonnet-5-5. Source: …". Only the string values of keys whose name contains "model" are read; a provider prefix (`anthropic/`) is dropped and the longest model key the name contains is used (`ModelCatalog.InfoKey`). Retired or within `SoonDays` (90) is a warning, later is information.

## Update checks for apps, plugins and skills (`UpdateChecker`, `UpdateSources`, `Versions`)
- Off until Settings `checkItemUpdates` is on; `updateHosts` lists the hosts the user allowed (one consent each). Neither is ever imported (`DataImport.Consents`). The check runs after the first scan when the last run is a day old (`UpdateView.Items`), shows the saved result at once, and is the same pattern as the model data check.
- An `IUpdateSource` (in `UpdateSources.All`, one class per kind of install) has an id, one host (null: reads only this computer) and `CheckAsync(UpdateContext)`: installed versions from files, never by running the app, against the latest from its host or a local copy. It names packages only; nothing about the user is sent. `UpdateSources.All` is `NpmUpdates` and `MarketplaceUpdates`.
- `UpdateChecker.RunAsync` runs only the sources whose host is allowed (or that have none); a source that fails keeps its last good result (marked, with why); a source whose host is no longer allowed is dropped. The report (`cache/updates.json`: when, and per source its items and message) is written whole through a temp file.
- `UpdateItem`: kind (App, Plugin, Skill), id, name, app, installed, latest, status (Update available, Up to date, Cannot check), why, source. `Versions.Compare`: 1.2.3, v1.2.3, 2026.4.0, pre-releases older than their release, build metadata ignored; hashes and free text are only equal or different (different counts as an update).

- npm source (`NpmUpdates`, apps.json `update`: `npm` package, `versions` folder, `command`): one request per package to `registry.npmjs.org/<package>/latest` (a scoped name's slash is encoded), only for names that match npm's form. Installed version: the global package's `package.json` (`NPM_CONFIG_PREFIX`, `%APPDATA%/npm`, `/usr/local/lib`, `/opt/homebrew/lib`, `~/.npm-global`, every nvm version), else the newest version-like name in the app's `versions` folder (Claude Code's native install keeps `~/.local/share/claude/versions/2.1.332`). Neither found but the app is on this computer: Cannot check ("its version is not recorded": Codex's own installer). Not on this computer: left out.
- Marketplace source (`MarketplaceUpdates`, no host, so it runs even with no host allowed): reads the app definition's `pluginManifest` (`installed_plugins.json`: version and `gitCommitSha` of each plugin at each scope) and `known_marketplaces.json` (each marketplace's folder and last refresh). The latest comes from the marketplace's `.claude-plugin/marketplace.json` entry: its `version`; else, for a relative `source`, the version in that plugin's own `plugin.json` (never outside the marketplace folder); else, for a git `source`, the `sha` it pins against the installed commit (`Versions` equals a short hash to the full one). An entry that pins nothing follows the repository's head: Cannot check. A plugin the marketplace dropped, or with no marketplace set up, is Cannot check. The row id is the plugin id, plus scope and project for a non-user install (`MarketplaceUpdates.KeyOf`). The source line says when the marketplace was last refreshed: the check is only as new as Claude Code's own refresh.
- Plugin update (`UpdateManager.PluginCommand`): the app's `pluginCommands.update` (`claude plugin update {plugin}`), the id checked like an install's; `UpdateView.UpdatePlugin` confirms, runs it, shows the output, rescans, and checks again. Claude Code needs a restart to use the new version.
- Update (`UpdateManager.Command`): the app's own `update.command`, else `npm install -g <package>@latest` only for an item found as a global npm package (`UpdateItem.Via`); built from the definition, never from the saved report; the program name and package name must match their forms. `UpdateView.UpdateApp` (the Apps page icon) and `UpdateView.UpdatePlugin` show the command in a confirm dialog, run it through `PluginManager.Run` (no shell, 5 minutes), shows the output, then checks again.
- Screens: Settings › Updates › Apps (`UpdateView.ItemSettings`: the daily switch, one switch per host with a consent dialog naming the packages, last check, per-source failures, Check now); the Plugins page shows the change in its Version column (`2.5.0 → 2.5.1`), an Update button, and an Updates filter (`ItemBrowser.Updates`); the Apps page gets a Version column (the installed version; an update icon after it when a newer one exists, its tip "old → new", a click updates; a dash with the reason when unreadable) and an Updates filter, only while the check is on and has seen an app (`AppsView.Updates`).

## Change alerts (`ScanDiff`, `Fingerprint`)
- last-scan.json keeps, per skill, plugin, command, agent, config file, server and hook: kind, name, app, path, the file time (config files only) and a hash. Skills and agent plugins: SHA-256 over each file's path and content (files up to 256 KB by content, larger ones by size; 300 files, 4 MB per folder). Servers and hooks: SHA-256 of the definition's JSON as written (command, arguments, address, env, matcher). The content itself is never saved, so no secret reaches last-scan.json.
- "Changed since" lists Edited with what changed: "files changed", "version 1.2.0 → 1.3.0" (plugins), "command or address changed" (servers; a row opens the Servers page), "command changed" (hooks; a row opens the Hooks page). A new file time with the same content is no change. Entries written by an older version carry no hash: they never report an edit until the next scan has one.

## Export to AGENTS.md (`AgentsExport`, `ContextSection.Export`)
- "Export to AGENTS.md" in the "Loaded into context" header builds one file from the instruction files the apps load in the project (at launch, imported, matching files, agent-decided) that are inside the project, not personal (`*.local.*`) and not AGENTS.md. One "From <file>" section each: front matter removed, "Applies to: <globs>" for rules that load only for matching files, lines already written (12+ characters) and `@AGENTS.md` imports dropped, a header comment naming the sources and the date.
- A preview dialog shows the text first. A new file is created (never over an existing one); an existing AGENTS.md is copied to the backups folder and replaced, and the write is refused if the file changed after the preview opened. Then a rescan.

## Usage page (`UsageReport`, `UsageView`)
- One page for every app with a log or database the usage parsers read (`UsageStats.Supports`): last 7 or 30 days, read in the background once per scan and period. Tiles (input, output, cache read, estimated cost, sessions), per-day bars stacked by app (the top 4 apps, then Other; tokens without cache reads), a table by app (a row opens the app page) and by model. Under the day bars, "When you work": `UsageHours.ByWeekday` gives, per weekday (Monday first), the tokens of each hour on an average day of the period (the sum over the days of that weekday, divided by how many such days the period has, an idle day counting), drawn by `WorkHours` as 7 panels on one scale with `MonotoneCurve`; a tip names the day's total and busiest hour. The hours come from `HourUse` rows per file (`UsageStats.Parsed.Hours`, cached with the buckets; the cache key carries `sessions1`, so older cache entries are read again once). "Where it went" (`UsageMap.Build`, `UsageView.Heat`): the 7 projects with the most cost get a row, the rest are summed as Other, one column per day of the period; a cell's shade is the root of its share of the largest cell (4 steps, so a small day still shows); with no priced model the cells are tokens. A cell opens the sessions that had replies that day in that project (`UsageMap.SessionsOn`, from `UsageStats` `Spans`: one per log file of an app whose file is a session, so not a database such as OpenCode's) with when, app, minutes in use and tokens; a row calls `Ctx.OpenSession` (the Logs page opens that file: `LogsView.Select`). Cost is the app's own figure where its log has one, else an estimate from the model data (`ModelCatalog`); models without a price are left out of the cost. The per-app Usage card on an app page is unchanged (it also has per-project figures, accounts and live limits).

## Plan & limits (`LimitsService`, `LimitProviders`, `LimitsView`)
- Off by default per app; turning it on shows what is read and where it is sent. Refresh interval in Settings (minutes, at least 1); pages show the last reading (“Updated 40 s ago”) and request a refresh only when due; one call at a time per app. 401/403 → "sign in again" and no further calls until the credential file changes; 429 → waits (Retry-After, at most 15 min); offline → keeps the last reading. Expired tokens are not refreshed.
- Claude Code: `.credentials.json` (without it, the `CLAUDE_CODE_OAUTH_TOKEN` variable, in memory only) → `GET api.anthropic.com/api/oauth/usage` (5-hour, weekly, per-model, extra usage; plan from subscriptionType/rateLimitTier). Codex: `rate_limits` in its session logs (no network); with live limits on and the log older than 10 min, `GET chatgpt.com/backend-api/wham/usage`. Copilot: Copilot CLI config.json or editor apps.json token → `GET api.github.com/copilot_internal/user`. Cursor: state.vscdb (read-only) → `cursor.com/api/usage-summary` (shape not published: only recognized figures are shown). Gemini CLI: oauth_creds.json → cloudcode-pa loadCodeAssist + retrieveUserQuota. All undocumented: replies are read leniently.
- "Full about HH:mm at this pace" from the rise between two readings.
- Weekly pace (app page, under the windows): providers only report the percent used now, so each reading is appended to `cache/limits/YYYY-MM.jsonl` and the last 8 days are read (`LimitHistory`; Codex also adds every `rate_limits` reading in its logs of those days, once a run).
  - `LimitPacing.Compute` takes the longest window with a known length (`Weekly` first; `5-hour`, `Daily`, `N-minute`) and reset: the even pace (0 % at the start, 100 % at the reset), the recent pace (the last 24 h of readings; the whole window so far with less than 3 h of them), when it fills or how much is left, and the 5-hour window inside it.
  - The 5-hour pace line needs the 5-hour window's share of the weekly one (weekly rise ÷ 5-hour rise over pairs of readings in the same windows, from the last 28 days, so it holds right after a weekly reset), shown once the 5-hour one has risen 10 %.
  - `SignInTerminal` (runs a provider's own sign-in command, `ILimitProvider.SignIn`, in a terminal window after a confirm; `LimitsView.SignIn` is the button and dialog)
  - `LimitsView.Pace` shows three cards (weekly: over / on (±5) / under the even pace; 5-hour: full before its reset or not; at this pace: the limit time, what is left, or lasts) and `PaceChart` draws it.
  - Limit resets (Codex only for now): with live limits on, each refresh also asks `GET chatgpt.com/backend-api/wham/rate-limit-reset-credits` (same host and sign-in; read only: the call on that path that redeems a reset is never made, a test checks it) for the unused resets and their expiry (`status` available, supported by the plan, not expired); it is `LimitSnapshot.Resets`. An error, 401 or odd reply there keeps the last list and changes no state. `ResetPlan.Compute` gives, per reset, the weekly window its expiry falls in: the percent a day from the weekly reset before it (from now when it expires in the current window) that is at 100 % by then. It assumes redeeming leaves the weekly reset date where it is (not confirmed for Codex). `LimitsView.ResetsCard` draws it with `ResetChart` below the Plan & limits card; the scroll position is kept between refreshes.
  - The use line is smooth (`MonotoneCurve`): readings in whole percents repeat a value, so it joins the points where the value changes (`Steps`), keeps a value that lasts 24 px or more flat (idle) up to 6 px before the next one, and draws monotone cubic curves through them (Steffen's limit: never above or below the readings it joins).

## Tray, widget and alerts (`AppHost`, `TrayHost`, `UsageWidget`, `AlertRules`)
- One process: `AiStackprint.exe` holds the tray, the limit checks, the widget, the alerts and the main window. `Program.Main` claims `SingleInstance` (Windows: mutex `Local\AiStackprint`; elsewhere `~/.ai-stackprint/app.lock`); a second start sends `show` (or what a notification's link asked: `show App:<id>`, `pause`) through a pipe only this user can open, named from a hash of the user and machine names, and exits. `--perf` skips it.
- `AiStackprintApp` makes the `AppHost`. Off (`trayEnabled` false) the app works as before: closing the window quits. On, the lifetime is `OnExplicitShutdown`; × hides the window (`MainWindow.Tray`: `Leave`, the page dropped, then `MemoryTrim` with the working set handed back on Windows), and only Quit (tray menu, the notice's Quit now) or the system ends the app. `--tray` (the login entry) shows no window and does not scan until the window is first opened; limits are then asked for the apps whose live limits are on.
- `LimitsTimer` belongs to the app: every 20 s it asks `LimitsService` (which keeps to the refresh interval); paused when the tray is off and the window is minimized or hidden. After each reading the tray (ring, tooltip, menu), the widget and `AlertRules` are updated on the UI thread.
- Tray icon: the ring of the most-used window the widget shows (all windows when it shows none), accent over the text color at 12 %, drawn as an .ico of 16, 20, 24 and 32 px in the taskbar's theme (Windows reads `SystemUsesLightTheme`); the app icon with no reading. Menu items are commands (tests run them).
- Widget: its own borderless window, a fixed 300 wide (`Widths.Widget`: the longest line, a warning, fits in Segoe UI); the card background is `Surface` at `widgetOpacity` (30–100 %); `WidgetLook` puts the widget's own theme (`RequestedThemeVariant`) and `Surface`, `Text`, `Muted` and `BorderKey` on its window, so they reach its card and gear only; the text, bars and border solid; opaque under the pointer. Rows and texts come from `WidgetRows` (see decisions.md › Tray, widget and alerts). Its place is saved when a drag ends (and on close) in `state.json`: per axis the side it is near, or the middle within ±100 (±75 up and down) DIPs, and its gap from that side (`WidgetPlacement`). It is put back at the same gap on the same screen (else the one holding the old one's middle, else the nearest), when it opens, changes size or the screens change, always wholly inside the work area.
- Alerts: `AlertRules.Check` (Core, pure) after each reading, with the keys sent so far (`UiState.AlertsSent`, dropped after 8 days) and the pause. Rules are `alertRules` in settings (`AlertRule`, a tree of `AlertNode` groups and conditions; the defaults in `default/settings.json`), with `alertHours` (`AlertHours`) or a rule's own hours; an "all apps" rule is checked per app with that app's windows, and a rule of one app with `overrides` replaces it there. While muted (outside the hours, or paused) rules are not checked; the first check after is silent (due keys are marked, nothing shown). The toast has the rule's note as a third line, and no sound when `sound` is false; sent only while the tray is on or the window is open. Windows: a toast through WinRT, called with COM function pointers so the app stays `net10.0` (no 25 MB SDK projection); unpackaged, it needs the app id `AiStackprint` (the toast's name and logo; an old id `AiStackprint.App`, which Windows showed raw, is removed) under `HKCU\Software\Classes\AppUserModelId` and the `aistackprint:` link under `HKCU\Software\Classes`, written only while alerts and the tray are on and removed when either is turned off or the app is uninstalled (Velopack hook). A click on the toast, and its Pause button, open that link, which starts a second copy that hands the message on. macOS and Linux, and Windows when a toast fails: `AlertPopup`, our own window at the bottom right (system notifiers there are still to do: `UNUserNotificationCenter` needs the signed bundle; D-Bus `org.freedesktop.Notifications` on Linux).
- Login entry (`LoginItem`): written only while the tray and Start at login are on: the `HKCU\…\Run` value `AI Stackprint`, `~/Library/LaunchAgents/io.github.aistackprint.plist` or `~/.config/autostart/ai-stackprint.desktop`, with the running exe (Velopack keeps it in `current` across updates) and `--tray`.

## Changing things
- Skills: `SkillManager.Install` copies a folder with `SKILL.md`; `SkillManager.Remove` moves it to `~/.ai-stackprint/backups/skills/<timestamp>/`. System-level and plugin-provided skills cannot be removed here.
- Plugins: `PluginManager` runs `pluginCommands` from the app definition (Claude Code: `claude plugin install|uninstall`) and shows the output.
- Apps: `AppCatalog.SaveUser` adds a custom app (refused for a built-in id or name); `AppCatalog.RemoveUser` deletes a custom entry from `apps.json`; `settings.json` holds hidden apps.

## Export and import (`DataExport`, `DataImport`, `TransferSection`)
- Export: tick Settings, Models, Apps, Projects; "Only my changes" (the default: settings that differ from defaults, your model overrides, custom apps) or "All values" (every setting, every model as this version has it). One JSON file `{version, exported, values, settings, models, apps, projects}`; paths under the home folder are written as `~/`. No state, caches, logs or secrets.
- Import: `Plan` reads the file and refuses invalid JSON, a file that is not an export and a newer `version`. The preview lists each change (now → imported), project folders that do not exist here (Locate… or skipped) and notes. `limitsEnabled` and `checkUpdates` are never imported. `Apply` copies each file it will write to `backups/import-<time>/` first, then merges: imported values go over yours, and only values that differ from defaults or the model data are saved. A custom app whose id or name is built in now is left out. Then the app reloads settings, apps and projects and rescans.

## Viewing and editing files
- `CodeView` wraps AvaloniaEdit with TextMate grammars (json, markdown, yaml, ini for toml, log). Light+/Dark+ follows the app theme.
- Config files: read-only until Edit; Save validates JSON (comments/trailing commas allowed; other formats unchecked), refuses if the file changed since it was opened, copies the original to `~/.ai-stackprint/backups/configs/<timestamp>/`, keeps the BOM choice. Files over 2 MB stay read-only.
- Logs page (`Logs:<id>`): an App drop-down at the top right (installed apps first) picks the app; there is no app list on the left.
  - Summary (7 d / 30 d / all): files, size, activity, error/warning lines, and for session logs sessions, prompts, tool calls, top tools, sub-agents, tokens, models. Computed in the background; parsed sessions cached by path+size+time.
  - Files: newest first; delete one, selected, or "older than 7/30/90 days" → Recycle Bin (Windows) or Trash (macOS `~/.Trash`, Linux freedesktop Trash). Only files the app listed can be deleted; recently modified files and session logs get a warning.
  - Watcher (`LogFolderWatcher`): the selected app's log folders (by pattern, sub-folders when the source has depth), events batched for 250 ms, plus a 10 s stat of the newest file.
    - New, removed or renamed files find the list again; a file that grows gets its size and time updated in place.
    - Leaving the Logs page releases the viewer, summary, watcher and grammars and compacts memory.
    - The open file is read again when Follow is on (otherwise a "New lines" button appears), off the UI thread: a session reads only what was written since (`SessionTail`, with `ISessionFeed`: Claude Code and Codex parsers keep their state between pieces, so a tool result written after its call still gets the tool's name) and its new steps are added at the end of the view (`ReadableLog.Append`; the view is built afresh only with the sub-agent graph, after a re-read, or past twice the steps it opened with).
    - The search results stay: the matches in what was added are put at their end (Raw searches only the new bytes).
    - New steps (Conversation) get an amber fill behind the text and a solid ring (Raw: amber lines) that fade out over Settings › Appearance › New log lines (default 10 s, 0–60, 0 = off; `fadeSeconds` in settings.json).
  - Viewer toolbar: search, Follow, Raw/Conversation, open file, open folder. No Reload (F5 reads again); the header says only when part of a large file is left out (size and time are in the file list).
  - Conversation: everything reads left to right; the assistant's messages leave 20 px free on the right, yours are indented 20 px from the left. A step whose opened text would equal its one-line header has no arrow.
  - Text in the Conversation view goes through `TextDecode.Prepare`: JSON (also inside a JSON string) pretty-printed, `\uXXXX`/`\n` escapes decoded, ANSI shell colors shown as colored runs (palette follows the theme), inline image data shortened; a "Show original" button undoes it per step.
  - Viewer: a long log is shown a window at a time (`LogWindow`): Conversation, Compact and Lines hold 5 MB, Raw 256 KB (in `CodeView`, line numbers optional, off by default).
    - It opens on the end; scrolling into the first or last quarter of the steps (or lines) reads the window a quarter further on, which replaces the view with the step at the top kept in place, so the steps far away are never read or built.
    - Only the steps near the view are built (60 lines or 20 cards at a time, at most five times that; the ones far away are dropped).
    - Every step keeps its file's own line (the end of a followed session too: `SessionTail` counts on from the lines before its window), so bookmarks and search results work anywhere in the file.
    - A text log split into numbered or dated files (`main.log`, `main1.log`, `app-2026-08-07.log`: `LogParts`) is read as one log, oldest first, with a line where one file ends and the next starts.
    - A format that is not read by lines (a whole JSON file, a database) is still read whole or cut to its last 8 MB.
    - Conversation = the steps parsed by an `ILogParser`; code fences, tool inputs and tool results are highlighted (results by the file a Read returned, or JSON/diff detection), built lazily when expanded.
  - Search covers the whole file (case, regex, "only matching lines"); results list with line numbers; clicking jumps to the line, loading the part of the file around it when it is outside the tail.

## Performance
- `AiStackprint --perf` (or `dotnet run --project src/App -c Release -- --perf`) starts as usual, then after the first scan opens every page in turn (Apps, the first installed app, Plugins, Skills, MCP servers, Usage, Logs, Health, the first project, Settings, Logs again, Dashboard) and closes. For each it records the time to build on the UI thread, the time until no loading icon is left (`Busy.Class` on every spinner), the CPU time used and the managed heap and working set after a full collection; plus launch (process start to window), the first scan with each step (cache load, collect, mcp, changes, health, safety, configs, cache save) and start (launch to a complete dashboard). Add `--no-animations` to measure with every motion off (whatever the Animations setting says), to compare with a run that has them.
- Rows are appended to `~/.ai-stackprint/logs/perf.log` (CSV: time, version, page, build_ms, ready_ms, cpu_ms, heap_mb, working_set_mb; page names only, no paths or content) and `perf-report.txt` shows the last run beside the one before, with the change in ready time. Run it twice before and after a change: the first start after a build reads files cold, and times vary by 10-20% between runs.
- Found this way: `SkillDoc.Read` sized its buffer to the 512 K limit (1 MB per skill, a full collection every few skills: the health step took 1.2 s instead of 0.2 s); folder listings carry each file's time so cache stamps need no extra call; `ScanCache.Save` writes only when a file was read; the usage card parsed every log twice.
- Session logs are read as UTF-8 lines (`LogReader.Utf8Lines`) and parsed as JSON straight from the bytes: no decoding to text and back, about half the time and a fifth of the allocations. `LogParsers.Json` hands out each line's element only until the next line (its document then goes back to the pool). The Logs summary counts with `ILogParser.Count` (the same numbers as `Parse`, without building the steps' text) over several files at once (at most 4).
- Pages are rebuilt on every visit and the old one must become garbage. Views live as long as the window and keep some controls in fields (search boxes, filter boxes, hosts that async work fills) and callbacks that capture page controls. Avalonia keeps a removed control linked to its old page's drawing (composition) tree, so one such control keeps that whole page in memory: after a visit to Skills, about 50 MB. So when another page opens, `MainWindow.Leave` calls the view's `Leave()`, which swaps those controls for new ones (texts, filters and selection are plain fields and stay) and drops callbacks into the page (`ItemBrowser`, `SkillFilter`, `DetailPanel`, `AppsView`, `McpView`, `UsageView`, `ProjectView` and its sections; Logs has `Release`). A refresh of the same page keeps them. `OnPause` reports only real changes and nothing after its box left the window, so a pause timer cannot rebuild a page that is gone. `PagesTests` checks that a left Skills page is collected.
- Prices are looked up once per model name and price table (`ModelCatalog.For`; changed model files make a new table): costs are asked for every usage event, and the scan for the longest matching key grew with the table (100k costs: 0.45 s with 200 models, 2.5 s with 2,000, 34 MB each); now about 8 ms and no allocations at any size.
- A publish for one platform (`-r <rid>`: the installers and the plain publish) is ReadyToRun (`PublishReadyToRun` in the app project): the app and library DLLs carry machine code next to their IL, so startup and first page visits need little JIT. Measured with `--perf` (win-x64, self-contained, 4 runs each): the window opens in 0.9 s instead of 1.7 s, the dashboard is complete in 2.1 s instead of 2.9 s, the first Skills visit takes 0.4 s instead of 0.8 s; the download grows about 8 MB (75 → 83 MB zipped), installed files about 18 MB. `dotnet run` and `dotnet build` are not ReadyToRun, so compare perf runs from published builds only.
- The start shows the last scan at once (`ScanSnapshot`, cache/scan-result.json: items, apps, Health findings, servers, hooks, permissions; a Health issue keeps its item as a place in the item list, which halves the file). It is used only when the same build saved it for the same data files (`ScanSnapshot.Key`: the version, the build's id and the bytes of settings.json, apps.json and projects.json, so it is known before they are read). `Program` starts reading it and working out the key before the window is built (`Preload`, generated JSON code: no type inspection), so the dashboard is built as soon as the window opens; only the Changes card waits ("Checking for changes…"). 1 s later (the donut unfolds on a quiet CPU) a scan checks it: when it finds the same result only the Changes card is built again (`DashboardView.ShowChanges`), otherwise the page. The `--perf` row "Shown" is launch until that dashboard is drawn. Measured (`dotnet run`, Release): the dashboard with data at 1.6 s instead of 2.7 s; reading the file 35 ms, the rest is building and drawing the first page. A published (ReadyToRun) build: the window at about 0.8 s, the data at about 1.1 s: the runtime and Avalonia start about 310 ms, styles and the first `Theme.Appearance` (fonts, once) about 130 ms, settings, apps and the window's controls about 250 ms, the first dashboard's build and draw about 340 ms. Tried and dropped: drawing the saved dashboard as the window's first page (the window opened 0.25 s later and the data no sooner) and making the page views on first visit (no measurable gain). Without a saved scan the start shows the loading dashboard until the scan is done, as before.
- After that nothing is checked on a timer: `ScanWatcher` watches what the scan reads (detect folders and config files by name in their folder, skill, plugin, command and agent folders whole, a missing one by its first missing name in the nearest folder that exists; in a project only the named paths, not the tree) and `MainWindow.Watch` scans again 2 s after the last change, at most once every 15 s, only while the window is shown and not minimized (a change while hidden waits until it shows). Those scans are quiet (no toast); the page is built again only when the result differs, and their changes join the ones shown since the start (`ScanDiff.Then`). The projects' checks run again when the scan differs or a project's files change (a second watcher on each project's whole tree, changes in node_modules, .git, bin, obj and the like not counted; not on Linux, where a watch per folder of a large tree can use up the system's watches), and the page is built again only when their findings differ. At start they still run once after the dashboard: what changed while the app was closed is only known by reading (they depend on every file of the project, so no stamp is cheaper than the walk). Watchers never count this app's own data folder (a project or app folder that holds it would start a check after every cache write).
- The project checks and the limits start 1 s after the first dashboard shows, so the donut unfolds on a quiet CPU (`MainWindow.Scan`). The startup scan does only what the dashboard needs, and runs its independent checks side by side (changes, health, safety, configs; each step's `--perf` time is its own). The projects' checks (`ProjectChecks.ForHealth`, which walk every project folder) run after the dashboard shows: the Health tile, the badge and the Health page wait for them with a loading icon (`AppState.ProjectHealth`). A page that is not shown loads nothing.
- Project folders are listed with one native pass (`ProjectFiles.Walk`, `FileSystemEnumerable`; 4 times faster than a call per folder) and the list is kept for 30 seconds, or until the next scan (`ProjectFiles.Forget`), because several checks ask for it. `ContextBudget.Below` reads each folder's file names once instead of a stat call per name, and the start folders of a project (`ProjectChecks.Nested`) are read side by side. On a project with 20,000 files this took the project checks from 1.8 s to 0.7 s.
- Long lists build only the rows on screen, short ones build every row: `Table.Virtual(cols, rowMakers, empty)` builds a normal table when the list has at most `Table.VirtualFrom` rows (the setting `virtualListRows` in settings.json, default 40, not on the Settings page; 0 = every list is virtual; measured on the skill rows: up to about 10 rows the two cost the same, from about 30 rows the virtual list is smaller and faster, at 60 rows 39 ms and 5 MB against 83 ms and 21 MB) and otherwise puts a `VirtualRows` panel in the page's own scroll viewer (the Skills, Plugins and Commands pages, an app's skills, the project page lists, the Models page and Health's areas, since Health shows every finding at first: 5 times the CPU and 40 MB more when its rows were all built).
  - A row's controls are made when it comes within about 480 px of the visible part (`EffectiveViewportChanged`) and thrown away when it is far; heights are measured once, unseen rows count with the average, and the scroll position is adjusted when a row above the screen turns out another height than guessed. 263 skills hold about 17 to 32 rows of controls (754 controls instead of 8,500); the heap with the Skills page open went from about 70 MB to 8 MB in a test, and in the `--perf` run Skills 88 MB to 26 MB, the project page 120 MB to 58 MB.
  - A row's maker is a `Func<TableRow>`: `SkillFilter.RowMakers`.
  - `Table.Build(..., batch)` (rows built in batches after the page is drawn) stays for tables that are long but not big enough to need this.
- The startup scan reads each app on its own thread (`Scanner.Collect` runs `CollectApp` per app with PLINQ, `AsOrdered`, so the result keeps the apps' order): in a `dotnet run` build (Release, `--perf`) the collect step went from 876 ms to 349 ms, the scan from 1.54 s to 0.97 s and start (launch to a complete dashboard) from 3.96 s to 3.35 s. Each app only reads files; keep it that way (no shared lists or statics in the readers). The installed font list of Settings › Appearance is read once (`AppearanceSection._installed`).
- Per-file results are kept on disk (`FileMemo<T>`, `cache/log-counts.json`, `log-text.json`, `usage-files.json`): what the Logs summary and the Usage page work out from one log file (session counts, error and warning counts, usage buckets) is stored by path and valid while the file's size and time are the same and the program version is the same, so a start reads only the files that changed (usually the newest). Measured on 450 MB of Claude Code and 120 MB of Codex logs: the summaries 1.5 s → 0.05 s, usage 0.9 s → 0.15 s. A missing or damaged cache file is worked out again; files that no longer exist are dropped when it is written. Tests run on a made-up home (`TestHome`), so they never write the real cache.
- Memory: a shown control costs about 8 KB of heap (text layouts), so what matters is how many controls a page holds; a page that is left is released (checked with a weak reference), and `MemoryTrim` hands the memory back to the system 2 s after the last page change. GC settings (gen0 size, conserve memory) made no difference in the `--perf` run; the working set at start (about 300 MB with a 22 MB heap) is mostly the runtime, Avalonia and Skia, and a ReadyToRun publish is about 30 MB lower and starts about twice as fast as `dotnet run`.
- Memory limit: the app stays under 500 MB working set.
  - The `--perf` run ends with the largest session log on this machine: opened in Logs, its whole session searched for a common word, then every file of its app; its last row is the peak working set of the run and the report says whether it stayed under the limit (`PerfLog.MemoryLimitMb`).
  - Then "Tray only": the window hidden as × does with the tray on, measured 5 s later (goal: under 80 MB working set).
  - A whole-session search and the steps around an earlier sub-agent read the session in 4 MB batches (`SessionSearch.Steps`, `ISessionFeed.Take`) instead of parsing the file whole; the times of each sub-agent file are kept in `cache/agent-times.json`; a results list builds 100 rows at a time ("Show 100 more").
  - Measured on a 121 MB session: the peak went from 515 MB to 471 MB.
  - Then the project checks: the start folders read the same instruction files again for every app, so one check run reads each file once (`ContextBudget.ReadOnce`), `ContextBudget.Below` lists a folder once and makes strings only of the names it looks for, and `GitIgnore.Apply` matches each folder once (20,000 files: 260 ms and 44 MB → 85 ms and 0.3 MB); a project of 20,000 files: the checks 275 ms and 64 MB allocated → 186 ms and 10 MB, and the peak 471 MB → 380 MB.

- Date and time: what the app keeps is UTC (`state.json` times are `*Utc`, a project's `added`, the last-scan snapshot, internal clocks); times that come from outside (log lines, limit resets, file times) are converted to local time when read and shown as local time with no zone, in `yyyy-MM-dd HH:mm`; a date without a time (a model's retirement, the model data date) is a plain `yyyy-MM-dd` and picked in a date picker. `crash.log` lines carry the offset (`+07:00`) so a report is not ambiguous. File names of backups use local time.

## Crashes
`CrashLog` writes any error that closes the app (and failed background work nobody waited for) to `~/.ai-stackprint/logs/crash.log`, with the version and OS; it does not keep the app running. On the next start `CrashNotice` shows a card once: Report on GitHub opens a prefilled new-issue page (`CrashReport`: last entry, home folder and user name removed, cut to fit the link); the user submits it in the browser, the app sends nothing.

## Appearance
Settings › Appearance: font family (installed fonts), base size 12–18, body and emphasis weight (one list, 300–700), log & code font and size (typed number, 10–18, default 14; search results in the log viewer use the same size), log line numbers, and accent / hover / selection colors for each theme (hex or swatches; a hint shows when contrast drops below 7.1:1). `Theme.Appearance` applies them; the UI is rebuilt so sizes take effect.

## Theming
- Colors: tokens in `Theme` (cards light `#F8F9FA` / dark `#262626`, blue / orange accent; the rest worked out from them for 7.1:1 text: see Color in `docs/design-system.md`). `Theme` sets both `W` resource keys and the Fluent palette so built-in controls match. Status colors have a text key (7.1:1) and a mark key (3:1); charts use the 8-color chart palette (`Theme.LightChart` / `DarkChart`, keys `W.ChartKey(1..8)`; past 8 series "Other" in gray).
- Level colors: chart slots 1–4 by default (System, Local, Project, User), overridable per theme. Order everywhere: System → Local → Project → User; ⓘ next to level filters explains each.
- Status: the "Installed" status is plain green text, no pill and no border.
- Font: Inter, Noto Sans, platform default. Monospace: JetBrains Mono, Cascadia Mono, Consolas.
- Theme: System (default, follows the OS), Light or Dark; saved in `settings.json`.

## Icons
- `src/App/Assets/icons.json`: UI icons (Fluent UI System Icons, 24 regular; `prompt`, `server`, `delete` and `tray` are our own, drawn in that style: 24 px grid, 1.5 px line). `src/App/Assets/logos.json`: app logos (LobeHub Icons, Simple Icons). Both embedded.
- Format: `{ "name": [ { "d": "<path data>", "o": <opacity, optional> } ] }` on a 24x24 grid; a leading `F1 ` means nonzero fill.
- `W.Icon(name)` and `W.AppLogo(logo, category)` render them in the inherited text color, so they follow the theme. Monochrome by design (no brand hex).
- App icon: an orange cat head whose face is the white stack of layers. `src/App/Assets/app-icon.svg` is the source (clear down to 16 px, so one drawing for every size); `app-icon.ico` (16 to 256 px, rendered from it) is the exe, window and Windows installer icon; `build/pack.ps1` makes the Linux and macOS icons from the SVG.
- The sidebar collapses to an icon rail (toggle at the top); collapsed items show tooltips.

## Usage card (app detail page)
- `UsageCard` appears for apps whose session logs have a usage parser (`ILogParser.Usage`: Claude Code, Codex; `ILogParser.UsageFile` for a database: OpenCode). It shows tokens by type (input, output, cache write, cache read), an estimated cost, a per-day chart (tokens or cost, last 90 days at most), and totals by model and by project, for 7 days / 30 days / all.
- `UsageStats` reads each file once (newest 8 MB, streamed as UTF-8 lines) into small per-day buckets plus its last 8 days of events, cached by path + size + time; the card's totals and `Live` share that one read. Only lines that can carry usage are parsed as JSON (Claude Code: lines with `"usage"`; Codex: session_meta, turn_context, token_count). Claude Code replies that are written on several lines are counted once (message id + request id). Codex totals are running counters, so each event is the difference from the one before.
- OpenCode (`OpenCodeUsage`, read-only SQLite): one event per assistant message in `message`, and one per session in `session_v2` (newer versions keep no per-message tokens). Its output excludes reasoning, so reasoning is added to output. Its own `cost` is used when above 0 (0 also means "no price in OpenCode"), else the model data.
- Cost: `ModelCatalog` (see Model data).
  - USD per 1M tokens; a model gets the price of the longest key its name contains; models without a price show tokens only; an unknown cache price counts at the input price (a 1-hour one at the short-cache price).
  - Buckets are split by what changes the price (`UsageBucket.Tier`, `Fast`, `UsOnly`; `CacheWrite1h` and `WebSearches` are counted in them): a reply whose input (input + cache read + cache write) is over a tier's `tokens` is priced at that tier, a field the tier leaves out at the base price; fast mode and US-only processing multiply by `multipliers.fast` / `.us`; web searches add `webSearch` each (a tile of their own).
  - Prices are applied when shown; the tier is fixed when a log is read, so the usage cache key includes every model's thresholds (`ModelTable.TierKey`) and changed thresholds read the logs again.
  - Claude gives these per reply (`cache_creation.ephemeral_1h_input_tokens`, `speed`, `inference_geo`, `server_tool_use.web_search_requests`); each Codex `token_count` event is one reply (checked on real logs: its `last_token_usage` equals the change in the running total), so its input picks the tier.
  - Prices are estimates from public list prices, so check them.
- A model row opens it on the Models page ("priced as …" or "no price" under the name); Add price opens the Add dialog for the first model without a price. An empty price is still unknown (0 means free). The chart uses its own theme keys (`Ap.ChartIn/Out/Write/Read`: chart slots 1–4).
- Limits (top of the card): `UsageStats.Live` gives use in the last 5 hours / 7 days and the current 5-hour block (a block starts at the first message after a 5-hour gap, on the hour). `ILogParser.Limits` returns percent used and reset time when the app logs them (Codex `rate_limits`); Claude Code does not log them, so only use is shown.

## Conversation view extras
- Peak context (`Session.PeakContext`, `ContextWindow`): the largest request of the main conversation (Claude: input + cache read + cache write per reply, sub-agents left out; Codex: `last_token_usage.input_tokens`), shown in the session summary as "Peak context 312K of 1M (31%)" against the window Codex logs (`model_context_window`) or the model data's.
- `ContextBlocks` splits injected text (`<INSTRUCTIONS>`, `<environment_context>`, `<system-reminder>`, `<!-- name:begin -->…<!-- name:end -->`) into collapsed "Injected" areas inside the message. `MarkdownLite` + `MarkdownView` render headings, lists, quotes, rules, tables and bold/italic/code/links as selectable text; code fences still use `CodeView`.
- `SessionGraph` lays out a lane per sub-agent (Claude: `agentId`) for the graph beside the steps (`AgentGraphCell`); there is no separate timeline panel. `LogEntry.Agent` carries the id.
- Plain `Txt` text is not selectable; right-click copies it (`MainWindow.CopyMenu`). Use `W.Sel` for text outside click targets (detail panels).
- Skills / Plugins / Commands / Agents pages and an app's Skills section: the filter tool bar (`FilterBar<T>`) with App (pages only), Level and for skills Invoked by and From, all multi-select with counts that follow the search and the other menus, and Group by Invoked by / From / both (collapsible headings). The last checked box cannot be unchecked. A menu with one value is hidden; filters reset when another app opens; a dashboard link to one app's rows leaves only that app checked (`FilterBar.Only`). UI in `SkillFilter`, labels in `SkillMatch`.
- Who can invoke a skill is a list (`Item.Invokers`: Agent and/or User from SKILL.md front matter), shown as "Agent only", "User only" or "Agent and User" in the filter, table and group headings.
- Apps page: category check boxes (plural labels, counts follow the search), kept while the app runs.
- Rule: one value per item (level, category) → check boxes; a combination per item (invoked by) → one choice. Filter rows use `FilterRow` (fixed-width label column).
- Alignment: `Row()` centers its children vertically; `Pills()` spaces with the panel (one line is 32 px); `SearchBox()` centers text and icon.
- Dots beside text (`WithDot`: level, chips, legends) are an inline of the TextBlock standing on the baseline, so they line up with the letters.
