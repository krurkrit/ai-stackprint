# Plan: App toolkit (apps → what they have, in one chart)

Written 2026-12-03; phases 1 and 2 built 2026-12-04 (ribbons grow in the first time, like the bars). Chosen from three ideas (rings, flow, dot print) shown in chat on 2026-12-03. Phase 3 built 2026-12-04: nothing is left, so this file can be deleted.

Each phase is one Conventional commit (or PR), ends with `dotnet format`, a 0-warning build, all tests passing, and the docs updated (`architecture.md` file map, `feature-map.md` row, `decisions.md` › Dashboard).

## Goal
One chart that shows, at a glance, how many plugins, skills, commands, agents and MCP servers this machine has, and which app has them. Left: one node per installed app. Right: one node per kind. Between them, a ribbon per app and kind whose width is the count. Hover a ribbon to see its count; click it to open that list filtered to that app.

## What exists today
- Rows: `Item` with `Kind` "Plugin", "Skill", "Command", "Agent" (plus "Config", "App", "Hook", not in this chart) and `App` (the app id that produced it). `Plugin` is set when a skill, command or agent ships inside a plugin.
- Servers: `McpServer` with `Apps` (a server can be used by several apps) and `Level`.
- The Dashboard tiles count plugins, skills and servers by level (`DashboardView`, `Tile`, `ByLevel`). Charts are drawn in Avalonia with no chart library (`PieChart`, `PaceChart`, `ValueChart`: `Render` overrides, colors from `Theme`, sizes from `Tokens.cs`).
- The lists already filter by app (`FilterBar`, `ProjectField` style menus).

## Design
- **Data (Core, `AppToolkit`)**: `AppToolkit.From(items, mcp, apps)` returns the nodes and ribbons, UI-free so it can be tested:
  - left nodes: installed apps that have at least one counted row, largest total first; apps past the 6th fold into "Others";
  - right nodes: Plugins, Skills, Commands, Agents, Servers in that fixed order (no kind with 0);
  - ribbons: (app, kind, count). Skills, commands and agents inside a plugin count once, under their own kind (the plugin also counts as a plugin);
  - a server used by two apps adds a ribbon to each: the Servers node shows the distinct count, and its tip says "shared by N apps" when the ribbons add up to more.
- **Drawing (App, `FlowChart`)**: a `Control` with `Render`, like `PieChart`:
  - node bars `Stroke`-thin columns at both edges, labels outside them (app name left; kind name and count right), both through `W.Txt` sizes;
  - ribbons as cubic Bézier bands (`StreamGeometry`), filled with the kind's chart color (`ChartKey(n)`, order fixed by kind, not by size) at low opacity; hover raises the ribbon to full opacity and dims the others;
  - height follows the total (min and max from `Tokens.cs`), so a machine with 20 items and one with 500 both read well; a ribbon thinner than 1 px is drawn at 1 px;
  - tooltip: "Claude Code → Skills: 84"; click: `x.Go(kind)` with the app filter set to that app.
- **Place**: a full-width Dashboard card "Apps" (`W.Section`), under the stat tiles, above "Plugins by app".  "Plugins by app" and "Skills by app" stay (decided 2026-12-04).
- **Empty and small**: no rows → the card is not shown; a single app → still drawn (one fan from one node).
- **Motion**: ribbons grow from the left the first time the numbers show (`Motion`), like the bars elsewhere.

## Phases
1. **Data**: `AppToolkit` in Core with tests: counts per app and kind, plugin contents counted once, shared servers, the "Others" fold, the fixed kind order, empty input.
2. **Chart**: `FlowChart` and the Dashboard card, light and dark; headless tests for the card's presence, tooltip text and the click target; a screenshot in `build/test-and-capture.ps1`. Mockup first (`docs/mockups/app-toolkit.png`) and the look agreed in `decisions.md` › Dashboard.
3. **Polish (optional)**: a Level switch on the card (All, System, Local, Project, User) that recounts the ribbons; keyboard focus on ribbons (Tab, Enter opens the list).

## Open questions
- ~~Replace "Plugins by app" and "Skills by app", or keep them?~~ Decided 2026-12-04: keep both; "Apps" is added above them. 2026-12-05: "Plugins by app" removed.
- ~~Count hooks too (a sixth kind)?~~ Decided: no; the chart keeps to what the list pages call items (`decisions.md` › Dashboard).
- ~~App logos on the nodes?~~ Decided: names only.
