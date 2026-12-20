# Plan: new charts (later)

Phases 1, 2, 3 and 4 are built; the rest are ideas only, drawn in `docs/mockups/graph-ideas.png` (sample data); each needs its interface agreed in `decisions.md` before it is built. Delete this file when the last phase is merged.

Each phase is one Conventional commit (or PR), ends with `dotnet format`, a 0-warning build, all tests passing, and the docs updated. Charts are drawn in Avalonia (no chart library), colors from `Theme`, sizes from `Tokens.cs`; lines use `MonotoneCurve` so they never overshoot the data.

## Phases (order to be confirmed)
1. **When you work (done)** (Usage page): tokens by hour of day, one small panel per weekday, smooth line. From the session logs' timestamps the usage parsers already read; the hour buckets go in the usage cache (`FileMemo`).
2. **Where it went (done)** (Usage page or a project page): a heatmap of cost per project per day, a cell opens that day's sessions. Needs usage buckets by project and day.
3. **Models: price against score (done)** (Models page, the Value tab): a scatter of price per 1M tokens (log) against the Artificial Analysis score, colored by provider, with a trend line; points above it are good value. Ties in with Providers (`plan-permissions-providers.md`).
4. **Every session (done)** (Logs page): one dot per session by weekday (minutes or tokens), a click opens it in the log viewer.
5. **What is shared** (Dashboard or Apps): a bubble network of apps and the skills, plugins and servers they share, from the scan; hover names a node.
6. **Lines changed (was "Code written"), per project and per session** (built 2026-12-20; see `decisions.md` › Lines changed) (Usage page and a project page; a session's total in the log viewer): lines added and removed by the agent, from the session logs' edit tool calls (Claude Code `Edit` / `MultiEdit` / `Write` and their `structuredPatch` results; Codex `apply_patch` hunks; other apps where their logs show edits). Per project: stacked bars of added / removed per day, and a table of projects by lines changed with cost per 100 lines. Per session: a row per session with lines added / removed, files touched, tokens and cost, sortable; a click opens the session. Counted when a log is read and kept in the usage cache (`FileMemo`), like tokens. To verify: which fields each app logs for an edit, and that a rejected or failed edit is not counted.

## Tests
Core: the bucketing (hour of day, project per day) and the line counts of each edit format (accepted, rejected, failed) on made-up logs; App: each chart in `PagesTests` and the screenshot run.
