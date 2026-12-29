# UI conventions

Short, checkable rules the user has asked for. Follow them in any new list, card or label. Product decisions are in `decisions.md`; sizes in `design-system.md`; text in `typography.md`.

## Names (use exactly)

| Where | Text |
|---|---|
| Side menu / page titles | Dashboard, Apps, Plugins, Skills, Commands, Agents, Servers, Hooks, Agents sync, Permissions, Usage, Models, Logs, Health, Settings |
| Routes (`MainWindow.Go`) | `Dashboard`, `Apps`, `Plugin`, `Skill`, `Part`, `Mcp`, `Hooks`, `Permissions`, `Usage`, `Models`, `Logs`, `Health`, `Settings`, `Projects`, `App:<id>`, `Project:<path>` |
| Pair order | "Plugins and skills" (cards, charts, text). Never "Skills and plugins" |
| Servers | MCP and LSP together; the Type filter says MCP / LSP |
| Health menu icon | `stethoscope`; Usage = `data_pie`; Usage limits = `top_speed`; Tray = `tray`; Commands = `prompt`; Agents = `bot` |
| Capital letters | "Plugins and skills by author" |

## Lists (tables)

Build every list with `Table.Build(cols, rows)`; make columns with `Cols` (`Table.cs`) so the same kind of column has the same width on every page.

1. **Order of columns:** main value first (name, file, event, rule); then scope from biggest to smallest: **App → Level → Type**; then details (Version, Holds, Runs, Matcher, Path, Note, Source); then the button column last.
   - Plugins: Plugin, App, Level, Version, Path. Skills: Skill, App, Level, Invoked by, Path. Commands: Command, App, Level, Path. Agents: Agent, App, Level, Path. Servers: Name, App, Level, Type, Runs, Note, Source. Hooks: Event, App, Level, Matcher, Runs, Note, Source. Permissions (one card per app): risk mark, Kind, Rule (note below), Level, File. Config files: File, (Read by), Level, Type, Holds, Path.
2. **Widths:** fixed pixel columns scale with the font. `Widths.ColApp` 116 (the app's name, without its logo), `ColChange` 150 (a few words), `ColLevel` 110, `ColType` 120, `ColVersion` 100, `ColStatus` 92 (an installed/not found pill), `ColCount` 80 (right-aligned numbers), `ColAction` 40 (one button), `ColActions` 112 (three), `ColButton` 132 (one text button, `Cols.Button`: "Set to 90 days" on a Health row), `ColRestore` 150 (Restore… and an icon button on History; any fixed width: `Cols.Fixed`). Name and Path columns are stars (`Cols.Name`, `Cols.Path`) and take the rest. Do not write a literal width for these; add a token if a new shared kind appears.
3. **Default sort:** A to Z on the first column, case-insensitive (`StringComparer.OrdinalIgnoreCase`), then App, then Level rank (`Levels.Rank`). Exceptions kept on purpose: Apps (installed first), Health (warnings first), Logs (newest first).
4. **Counts:** a column of counts uses `Cols.Count("Plugins")`, every one the same width; an app that is not installed shows `–` for 0 and a zero is in the muted color. Every empty value (a missing version, price or date) is `–` in the muted color, never a blank cell or a hyphen. A table with fixed columns that can be wider than the window (Apps) is wrapped with `Table.Scrollable(table, Table.MinWidth(cols))`: it scrolls sideways instead of cutting off the last columns (not for a virtual list, which scrolls inside the page).
5. **Rows** open the item (`Click`), the last column holds icon buttons (open file, open folder, copy path, remove), and an empty list says what is missing and, when filters exist, to clear them.

## Cards and pages

- A card with a title uses `W.Section(icon, title, body)`; a page is `Page(...)` with `H1` first.
- A period switch is a `W.Segmented`, biggest first ("All" or 90 days, then 30, then 7 days), on every page (2026-12-06: the Logs summary had pills 7 / 30 / All and "Every session" 7 / 30 / 90).
- An empty card says why it is empty and what would fill it (the Dashboard's Usage when no app found shows limits, Logs with no app or no log file), never a blank space or "Select …" with nothing to select.
- Names as people write them: categories capitalized, abbreviations in capitals ("CLI", "IDE"; `AppsView.Cap`), providers as their company writes them ("OpenAI", "xAI", "DeepSeek"; `ModelsView.ProviderName`), chips and tags capitalized ("Default"). A search box says what it searches in words ("Search name, description or author"); the field syntax is behind its ⓘ.
- A column that is empty for every row is left out (the Note column of Servers and Hooks; decided over all rows, so it stays put while filtering). An Apps group heading says what its number counts ("Agents 3 installed").
- Settings switches sit before their label, on the left, everywhere, the label beside the switch and never its content, so every label starts the same gap from its switch (`TraySettings.Switch`, or `TraySettings.Labeled` for a switch the code keeps). A page's long explanation is one line plus an ⓘ with the details (`PageIntro`). A long path breaks between folders, never inside a name (`ItemBrowser.PathCell`). A risky Allow is in the warning color, never green.
- Page order on the Dashboard: the "Apps" chart (a full-width card with its title, `decisions.md` › Dashboard and Apps, 2026-12-07), then Apps by category beside Usage, then the left column What plugins add → Skills by app ("Plugins by app" was dropped 2026-12-05: the "Apps" chart shows it), right column by author and recent changes.
- Every API call or long operation shows `Busy`; a refresh keeps old data with a small spinner.

## Code style that reviews check

Braces on every `if`/loop; Allman; `_camelCase` private fields; file-scoped namespaces; license header on every `.cs` (`dotnet format` adds it); files under about 250 lines (split as `Class.Topic.cs`); `ConfigureAwait(false)` in Core only; build with 0 warnings; Conventional Commit messages (`feat:`, `fix:` …) because they become the release notes.
