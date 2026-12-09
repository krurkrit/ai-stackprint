# Docs index

Find the doc for the task here, then read only the section you need: search its headings (`^## `) or the class name, never read a large doc whole. Sizes are given so you know which ones to search.

| File | Read it when |
|---|---|
| `feature-map.md` (10 KB) | you need to find where a feature lives (page, Core service, UI file, data, tests), or want the layer diagram |
| `recipes.md` (8 KB) | you are about to add an app, page, list, column, setting, service, icon, alert or widget option, or change model data |
| `architecture.md` (70 KB: search) | file map (one line per class: search the class name), data folder, model data, performance, theming, one section per area |
| `decisions.md` (36 KB: search) | before UI work, the section of the page or feature you change: product and UI choices already agreed |
| `design-system.md` (24 KB: search) | you need a size, spacing, radius, icon, motion or color token, or a shared component |
| `conventions.md` | you build or change a list, card, label or page name (column order, widths, sorting, wording) |
| `typography.md` | you write or change any text (helpers, weights, fonts, number style, overflow) |
| `testing.md` | writing tests: UI test rules, the seams that replace the home folder, network and OS, coverage, screenshots |
| `adding-apps.md` | you edit `default/apps.json` (schema) |
| `releasing.md` | you cut a release, change packaging or the build setup (SDK, package versions) |
| `install-macos.md` | how a Mac user installs the app today and what is missing for a smooth install |
| `fonts-inventory.md` | which family, size and weight each place on screen uses (and what differs from the ladder) |
| `font-color-comparison.md` | font and color per place, side by side with Fluent UI 2 and Material 3 |
| `plan-accounts.md` | plan, limits part done ("Add account" on the limits card): several accounts of a tool on one machine (`CLAUDE_CONFIG_DIR`, `CODEX_HOME`); usage, skills and logs per account not started |
| `plan-setup-sync.md` | plan, phase 1 (the grid) done: a grid of what differs between apps (skills, instructions, servers), then copy one item to other apps with a preview and backup |
| `plan-charts.md` | plan, not started: new charts (work by hour and weekday, cost heatmap, models price against score, sessions strip, shared-items network, code written per project and session) |
| `plan-languages.md` | plan, not started: a UI in more than one language |
| `plan-permissions-providers.md` | plan, phase 1 done (Permissions page): Providers, API-key presence, Tags, and a history of the app's own changes |
| `plan-updates.md` | plan, not started: daily update checks for apps, plugins and skills (like model data), and updating them after a confirm |
| `plan-alert-rules.md` | plan, phases 1–3 done (rules with AND / OR groups, active hours, Settings › Alerts and the rule editor): "Alert me…" on the limits card next |
| `plan-app-toolkit.md` | plan, not started: one Dashboard chart with ribbons from each app to its plugins, skills, commands, agents and servers |
| `plan-team-limits.md` | plan, not started: a team shares limit readings (not quota or tokens) and hands tasks over |
| `plan-usage-archive.md` | plan, not started: the app keeps daily usage counts after tools delete their logs, and a history for tools with none |
| `history/` | finished plans (settings and models; tray, widget and alerts, with what is left to verify by hand). Reference only: the docs above hold what is true now |
| `mockups/` | the agreed tray, widget and alert mockups (PNG, with the HTML they were drawn from) |

Keep these in step with the code: a new or renamed file updates the file map in `architecture.md`; a new page, route or column kind also `feature-map.md` and `conventions.md`, in the same change.
