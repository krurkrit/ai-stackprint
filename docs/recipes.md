# Recipes

Step lists for the common changes, so an agent does them without exploring. Each lists the files to touch, in order. Always finish with `dotnet build -v q -nologo` (0 warnings), `dotnet test -v q --nologo`, `dotnet format` (then `git checkout` any file the formatter changed that you did not edit). Find the area in `feature-map.md` first; do not read big data files whole (`logos.json`, `icons.json`, `apps.json`, `models.json`: search by name).

## Add or change an app (data only)

1. `default/apps.json`: add or edit the entry (schema in `adding-apps.md`). Paths that are not documented by the vendor get a `notes` field; do not present them as fact.
2. Logo: a key in `src/App/Assets/logos.json` (see "Icons and logos" below).
3. Test: extend `tests/AiStackprint.Core.Tests/AppCatalogTests.cs` or `ScannerTests.cs` if behaviour, not just data, changed. No per-app `if` in `Scanner`.

## Add a plugin manifest format, context rule or live-limit provider

- Plugin format: implement `IPluginReader` (`PluginReaders*.cs`), register in `PluginReaders.All`, test in `PluginReadersTests`.
- Context rule: `IContextRule` in `ContextBudget.Rules` (`ContextRules*.cs`), the app's `context` field; test in `ContextTests`.
- Live limit: `ILimitProvider` in `LimitProviders.All`; network only for apps the user turned on, one call per interval, only its own host, tokens in memory only; test in `LimitsTests`.

## Add a page

1. View class `src/App/Ui/<Name>View.cs` with `Build()` returning `Page(H1("<Title>"), …)`; keep a field control through rebuilds with `.Free()` and implement `Leave()` to drop callbacks (see Performance in `architecture.md`).
2. `MainWindow.cs`: field, route in the `_view switch` in `MainWindow.Actions.cs`, nav button in `RefreshNav` (icon key from `icons.json`), `Leave` case.
3. `CommandPalette.cs` page list; `MainWindow.Perf.cs` page list.
4. `tests/AiStackprint.App.Tests/PagesTests.cs`: add `("<Title>", () => new XView(x).Build())` to the page list; mark UI tests `[AvaloniaFact]`.
5. Docs: a row in `feature-map.md`, the route in `conventions.md`, a section in `architecture.md`, and the file in its file map.

## Add a list (table) or a column

1. Columns: `Cols.Name/App/Level/Type/Version/Count/Path/Action(s)` from `Table.cs`; order and widths per `conventions.md`. A new shared kind of column → a `Widths.Col…` token in `Tokens.cs` and a `Cols` factory.
2. Rows: build `TableRow(cells[], click, selected)`; the number of cells equals the number of columns.
3. Sort A to Z on the first column (case-insensitive), then App, then Level.
4. Empty text says what is missing; filters get a "Clear" hint.
5. Test the page title and loading in `PagesTests`; test search or filter logic in the matching Core test, not in UI.

## Add a setting

1. `default/settings.json`: key, default, comment (the only place defaults are written; a test fails otherwise).
2. `Settings` class property; read defaults with `SettingsStore.Defaults()`, never `new Settings()`.
3. UI: a row in the right `*Section` (Settings page). Values the app remembers that are not preferences go to `UiState` (`state.json`).
4. Renaming a key or changing its type or meaning needs a new format version and an upgrade step (`VersionedJson`); adding or removing a key does not.
5. Test in `SettingsStoreTests`.

## Add a text, or move a page's texts out of the code

1. `default/strings.json`: an id (`page.what`, `common.` when several pages use it) and the English text; a `note` when a translator could misread it, `safety: true` in a dialog that asks before something is sent, changed or deleted. A text with a number that changes its words has plural forms (`one`, `other`).
2. `T.Get("page.what", ("count", n))` where the control is built, never in a static field. A whole sentence is one text: do not join pieces, word order differs between languages.
3. Moving a page: when all its texts are out, add its file to `HardCodedTextTests._moved`. Files not in that list still have their texts in the code. A value that only looks like text (a level in the scan) goes in `_data` for that file.
   - What is compared, saved or filtered by stays a value; only what is shown is a text. A filter's label is an id (`_bar.Add("filter.level", …)`), a level is shown with `Levels.Name`, a category with `AppCategories.Plural`.
   - A text in a static field, a constant or a default parameter stays in the language of the start: use a method or property, or `string? x = null` and `x ?? T.Get(…)`.
   - Dates: `T.Date(at, "date.day")`, a pattern by id. `Toast.Copy` takes the whole sentence it says.
   - Write ids in full (never joined from parts), so the tests can find them. Logs, exports and crash reports stay English.
4. A text made in Core is a `Phrase`: `Phrase.Of("finding.project.empty", ("file", name))` (id and values), and the page shows it with `T.Get(phrase)`, so it follows the language without a rescan, also from a cache file.
   - `Phrase.List` ("a, b and 3 more"), `Phrase.Sentences`, `Phrase.Dots` ("a · b"), `Phrase.Level`; `Phrase.Raw` for words that are not the app's (an error of the system, a name from a file). `phrase.English` for logs, exports and `ChangeNote`.
   - Never `$"{phrase}"` or `"…" + phrase` in the UI: that is English. Something that cannot be done throws `SaidException(phrase)`; the page shows `T.Error(e)`.
   - A fixed set that is compared or saved (a state, a kind) stays a value in Core; the words are in a `…Names` class in the UI. When a Core file is done, add it to `HardCodedTextTests._movedCore`.
5. Rewording keeps the id; a new meaning or other placeholders get a new id.

## Add a service in Core

`src/Core/Services/<Name>.cs`: no Avalonia, `ConfigureAwait(false)` on awaits, catch only expected IO/JSON exceptions, never swallow broadly, read-only unless it is one of the writers named in `AGENTS.md` and gated by a confirm dialog. Add tests in `tests/AiStackprint.Core.Tests` (run alone with `dotnet test tests/AiStackprint.Core.Tests -v q --nologo`). Keep a file under about 250 lines; split as `Class.Topic.cs`.

## Icons and logos

- UI icon: path data in `src/App/Assets/icons.json` under a snake_case key. Source: Fluent UI System Icons, 24 px regular (`https://github.com/microsoft/fluentui-system-icons`, `assets/<Name>/SVG/ic_fluent_<name>_24_regular.svg`). Take the SVG `d`, prefix `F1 `, one `{"d": …}` per `<path>`. Use the key in a call like `Go("stethoscope", …)` or `Icon("name", IconSize.S)`. When Fluent has no fitting icon, draw one in its style: 24 px grid, 3 px margin, 1.5 px line as a filled outline (nonzero), round ends and corners.
- App logo: `logos.json` (LobeHub Icons, Simple Icons), referenced by the app's `logo` field.
- Preview all: generate an HTML sheet from the two JSON files (strip the `F0/F1` prefix), do not commit it.

## Add or change a colour, size or font

Colours: `Theme.cs` only (color tokens, light and dark palettes, user overrides); views use `W` resource keys through `W.Themed`. Sizes: `Tokens.cs` and `design-system.md`. Fonts and weights: `typography.md`. `DesignTokenTests` fails on a literal size.

## Change an English text

Rewording keeps the id. A text that gets another meaning, or other `{placeholders}`, gets a **new id**: the languages in `languages/` have the old text under the old id, and it would show with the wrong meaning (or not at all). A new language needs its plural rule in `PluralRules` and its names in `LanguageLocale`.

## Model data

Never edit `default/models.json`. Change `tools/ModelData` (`Generator`, `Checks`, `Writer`) and its tests in `tests/ModelData.Tests`. The weekly `models.yml` workflow regenerates the file and opens the `bot/models-update` PR, merged on its own when the tests pass (see `feature-map.md`). The user's own changes live in `~/.ai-stackprint/models.json`.

## Release

Push tag `v<major>.<minor>.<patch>`; the version comes only from the tag (MinVer). `release.yml` builds all three platforms with Velopack and publishes notes from git-cliff, which reads Conventional Commit titles. See `releasing.md`.

## Tray, widget or alerts

Rules first: `AGENTS.md` › Background running and Alerts; agreed look: `decisions.md` › Tray, widget and alerts.
- Widget rows, texts and which windows show: `WidgetRows` (Core, pure; test in `WidgetRowsTests`). Drawing only: `UsageWidget.Rows`.
- A new alert: usually a rule, data in `alertRules` (`default/settings.json` for a default one; its text is generic unless `AlertRules.Texts.Make` has one for its id). A new thing a condition can look at: an `IAlertMeasure` (nested in `AlertMeasures`, listed in `AlertMeasures.All`), its comment in `default/settings.json`; tests in `AlertRulesTests`. A new event: `AlertRuleCheck` (valid events), `AlertRules.Due`, `AlertRuleText.Sentence`. Toast XML: `Notifier.Windows.Xml`.
- A tray menu item: `TrayHost` menu, as an `Act` command (tests run it through `Command.Execute`).
- Debug the tray: start the app as usual (the tray is on by default; `--tray` starts hidden, as at login). Quit a running installed copy first, or the debug start only hands "show" to it and exits.
- A tray option: the setting, then `TraySettings.Tray` (Settings › Tray and the tray menu's Settings window both show it). A widget option: `TraySettings.Widget` (the widget's gear only).
- App-level state (window open or not, timer, tray): `AppHost`; the window only reads it through `Ctx.Host`.
- Tests: `TrayWidgetTests` (`Host()` builds an `AppHost` with seeded readings; fakes in `.Fakes.cs` replace login, notifications and the lifetime). `AppHost` applies the settings' theme in its constructor: set `RequestedThemeVariant` after `Host()`. Run `--filter FullyQualifiedName~TrayWidget` (about 5 s); screenshots with `STACKPRINT_SHOTS=<folder>`.

## Cheap-work habits for agents

- Search by symbol or heading, then read only that range (`docs/README.md` gives each doc's size; `architecture.md`, `decisions.md` and `design-system.md` are searched, never read whole). Large data files are listed in `AGENTS.md`.
- Edit with exact-string replacements; run the formatter once at the end.
- Build the one project you changed while iterating (`dotnet build src/Core -v q -nologo`), the whole solution once before finishing. If `AiStackprint.exe` is running, the app project cannot overwrite its output: ask the user to close it.
- Run only the affected tests while iterating (`--filter FullyQualifiedName~Part`), all tests before finishing.
- Report what you could not verify (for example, a look at the running UI).
