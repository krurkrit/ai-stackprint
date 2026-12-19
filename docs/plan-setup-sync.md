# Plan: agents sync (compare apps, then copy)

Phase 1 built (2026-12-09). Phase 2: copying a skill or the instruction file to an app without it built (2026-12-13); replacing a whole skill and Restore are not, but are agreed (2026-12-19, mockup `docs/mockups/agents-sync-replace.png`, `decisions.md` › Agents sync). Written 2026-12-09. Mockup agreed: layout B (a grid, one column per app) in `docs/mockups/setup-sync.html`. Nothing is decided past what is listed under "Decided".
Each phase is one Conventional commit (or PR), ends with `dotnet format`, a 0-warning build, all tests passing, and the docs updated. Delete this file when the last phase is merged.

## Goal
See at a glance which skills, instruction files and MCP servers one app has that another lacks or has differently, and copy one item to other apps without overwriting anything unseen.

## What others do (their own pages, read 2026-12-09; not tried)
- HarnessKit: a grid per tool with differing cells highlighted, a diff, "Copy what's missing", via its own `harness.yaml` that it writes to each tool's native files. Backup not mentioned.
- Ruler, rulesync, skillshare, vsync, agentsync, agsync: one-way from a central file or folder out to each tool (generated files, symlinks or copies). Only vsync and agentsync preview (`--dry-run`); only agentsync backs up and can revert.
- Ours: **no central file.** The grid reads the real files, so it cannot drift from them. A copy previews first and backs up first.

## Decided
- Layout B: rows grouped by kind (Instructions, Skills, MCP servers), a column per installed app that can have that kind; compact cells (ok, differs, missing, n/a) with detail on hover; the item column fixed and the rest scrolling sideways; "Only rows that differ" on by default; an app picker to hide columns; a Level switch (User, or one project); search.
- No automatic sync, ever. Nothing changes until the user confirms in a dialog.

## Phase 1: the grid (read only, no new writer)
- Core `SetupCompare`: input the scanned items and config files; output rows `(kind, name, cells[app] = Same | Differs | Missing | NotSupported)` and, for Differs, which copy is newest and a text diff.
- Same means identical content after trimming line endings; a skill is its whole folder (every file's hash), an instruction file its text, an MCP server its command, args and url (env values never read or shown).
- Instructions: `CLAUDE.md`, `AGENTS.md`, `GEMINI.md` and the others are one kind ("Global instructions") compared across apps by text, because most tools accept the same Markdown. Cursor/Windsurf rule folders are listed but only compared when one file.
- MCP servers: compared by name and command from each app's own file (JSON, TOML or YAML, read through the existing `McpServer` scan); never written in phase 1.
- UI `SetupSyncView` under Apps (or its own page: decide with the mockup), `W.Section` cards per kind, `Busy` while comparing, cell click opens a detail panel (diff, both paths).
- Tests: Core with temp folders (same, differs, missing, n/a, folder skill with an extra file, line endings), one headless UI test.

## Phase 2: copy one item (the first new writer)
- Needs the AGENTS.md "scanner is read-only; only these change things" rule extended with `SetupSync` (like `SkillManager`): writes only after a confirm dialog that lists every file it will create or replace.
- Skills only at first: copy a skill folder from app A's user (or project) skills folder to app B's, using the folders in `default/apps.json`. Creating a new folder is allowed; a name that exists is "replace" and shows the diff.
- Backup: every replaced file or folder goes to `backups/sync-<date>/<app>/...` first (the same place `ConfigEditor` uses); the dialog says where. **Restore** puts it back, refused if the file changed since (like `ConfigEditor`).
- Refused: a path outside the app's known skill folders, a symlink target, a system-level folder, an item that changed on disk after the preview.
- Instructions copy (`CLAUDE.md` to `AGENTS.md`) as a second step, always as a diff with a per-file confirm; never merges, only replaces whole file after backup.
- Tests: temp home, copy creates folder, replace backs up, restore, changed-after-preview refused, path escape refused.
- Still to build (agreed 2026-12-19): "Replace <app>'s copy…" (whole folder: replaced, added and removed files, backup first) and the "Backups (N)" dialog with Restore (backs up the current copy first; refused when the copy changed since). Both widen what `SetupSync` writes, so its line in `AGENTS.md` › Rules is updated in that commit.

## Phase 3: MCP servers (maybe)
Formats differ (JSON, TOML for Codex, YAML for Goose/Continue) and entries hold secrets in `env`. Only after phases 1 and 2 are used; copy command, args and url, leave `env` empty with a note. Not promised.

## Rules that apply (from `AGENTS.md`)
- Data, not per-app branches: where each app keeps skills and instructions comes from `default/apps.json`; a format that needs code is an `IPluginReader`-style class, not an `if` in the scanner.
- No network. Nothing about the setup leaves the computer; no export of the grid by default.
- Files stay small (about 250 lines): `SetupCompare.cs`, `SetupCompare.Skills.cs`, `SetupSyncView.cs`, `SetupSyncView.Grid.cs`; one line each in the file map and a row in `feature-map.md`.

## Decisions needed
1. ~~Page~~ Its own page after Hooks (done in phase 1).
2. ~~Phase 2 writer~~ **Approved 2026-12-09**: `SetupSync` may be added to the AGENTS.md list of things that change files (skill copies only, after a preview and confirm, backup first). The AGENTS.md line is added in the phase 2 commit, when the class exists.
3. Whether a skill that differs only by file dates or line endings counts as Same (proposed: yes).

## To verify before building
- That the skill folders in `apps.json` are the ones each tool really reads (paths for some apps are best-effort; see their `notes`).
- Whether tools that share `~/.agents/skills` (shared-agents, Amp) should show as one column.
