# Plan: new charts (later)

Not started. Ideas only, drawn in `docs/mockups/graph-ideas.png` (sample data); each needs its interface agreed in `decisions.md` before it is built. Delete this file when the last phase is merged.

Each phase is one Conventional commit (or PR), ends with `dotnet format`, a 0-warning build, all tests passing, and the docs updated. Charts are drawn in Avalonia (no chart library), colors from `Theme`, sizes from `Tokens.cs`; lines use `MonotoneCurve` so they never overshoot the data.

## Phases (order to be confirmed)
1. **When you work** (Usage page): tokens by hour of day, one small panel per weekday, smooth line. From the session logs' timestamps the usage parsers already read; the hour buckets go in the usage cache (`FileMemo`).
2. **Where it went** (Usage page or a project page): a heatmap of cost per project per day, a cell opens that day's sessions. Needs usage buckets by project and day.
3. **Models: price against score** (Models page): a scatter of price per 1M tokens (log) against the Artificial Analysis score, colored by provider, with a trend line; points above it are good value. Ties in with Providers (`plan-permissions-providers.md`).
4. **Every session** (Logs page): one dot per session by weekday (minutes or tokens), a click opens it in the log viewer.
5. **What is shared** (Dashboard or Apps): a bubble network of apps and the skills, plugins and servers they share, from the scan; hover names a node.

## Tests
Core: the bucketing (hour of day, project per day) on made-up logs; App: each chart in `PagesTests` and the screenshot run.
