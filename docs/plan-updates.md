# Plan: update checks and updates for apps, plugins and skills (later)

Phases 1–4 built (interface, core, apps from npm, Claude Code plugins); phase 5 built for skills from plugins and git clones (2026-12-19), skills tools still to verify; the Dashboard's Updates card built (2026-12-19); phase 6 not started. Replaces the plugin-only plan. The interface is designed first (mockups in `docs/mockups/`, then `decisions.md`), then each source is built on its own. Delete this file when the last phase is merged.

Each phase is one Conventional commit (or PR), ends with `dotnet format`, a 0-warning build, all tests passing, and the docs updated.

## Goal
Show which installed apps, plugins and skills have a newer version, and update them from AI Stackprint, the way model data is kept fresh: a check at most once a day (and Check now), results cached, nothing sent about the user.

## How it works (same pattern as `ModelDataUpdate`)
- **Off until turned on**: Settings › Updates gets "Check apps, plugins and skills for updates" (one switch per source host, with a consent dialog naming the hosts), and Check now. Daily at most; the last check time is shown.
- **Check** (`UpdateCheck`-style service per source, behind an `IUpdateSource` list like `ILimitProvider`): installed version (read from files, never by running the app) against the latest (registry, or a local marketplace copy that needs no network). Results go to `cache/updates.json`; the last good copy stays on any failure.
- **Show**: an "Update available" mark (`1.2.0 → 1.3.0`) on Apps, Plugins and Skills rows and in the detail panel; an Updates filter menu; a Dashboard Updates card (a bar per kind, the first five); a tray alert only if alerts are on.
- **Update** (only after a confirm dialog that shows the command): the app's own updater, run without a shell with whitelisted arguments, like `PluginManager`. Skills are backed up to `backups/` first. Never automatic.
- The scanner stays read-only; data per app is in `default/apps.json` (an `update` block: source type, package id, update command), no per-app `if`.

## Sources
| Kind | Installed version | Latest | Update |
|---|---|---|---|
| Apps from npm (Claude Code, Codex CLI, Gemini CLI, Qwen Code, OpenCode …) | the global package's `package.json` | registry.npmjs.org `<package>/latest` | the app's own command where it has one (`claude update`), else `npm install -g <package>@latest` |
| Desktop apps and editors (Cursor, Windsurf, Claude Desktop, Zed …) | the app's own version file or installed program entry | their own updater only | show "newer version: open the app to update"; no install by us |
| Claude Code plugins | `installed_plugins.json` | the local marketplace copy (offline); refreshing it needs the network | `claude plugin update` (`pluginCommands.update`) |
| VS Code-style extensions | the extension manifest | Open VSX or the VS Code marketplace (per app) | the app's CLI where it can install an extension by id |
| Skills from a plugin | the plugin's version | as the plugin | updating the plugin |
| Skills from a git clone | the folder's commit (read `.git` files) | the branch head from `api.github.com` (decided 2026-12-19; other hosts cannot be checked) | `git pull` in that folder, after a backup |
| Skills installed by a skills tool (lock file with a source) | the lock file | its source | that tool's own update command |
| Skills with no recorded source, plugins from a local folder | — | cannot be checked: say so | — |

## To verify before building
- Each npm app: its package name, where the global install lives on each OS, and its own update command.
- Claude Code: `claude plugin update`, the marketplace layout and refresh command.
- Each VS Code-style app: its registry, and whether its CLI can install or update an extension by id.
- Skills: which skills tools record a source, where their lock file lives and their update command (the mockup's skills-tool row is a placeholder). The git remote is checked through the host's API (decided 2026-12-19).

## Phases (order to be confirmed)
1. **Interface (done: `docs/mockups/updates.png`, `decisions.md` › Updates).** Mockups: the row mark, the Updates filter, the Dashboard tile, the confirm dialog with the command, Settings › Updates with the consent dialog and last check.
2. **Core (done).** `IUpdateSource`, version comparison (semver where possible, else "different"), `cache/updates.json`, the daily schedule beside `ModelDataUpdate`.
3. **Apps from npm (done)**, with the update command per app in `apps.json`. Found on a real install: Claude Code (native) keeps its versions in `~/.local/share/claude/versions`; Codex CLI's own installer records no version, so it says "Cannot check" unless it is an npm package; Gemini CLI is a global npm package.
4. **Claude Code plugins (done, offline against the marketplace copy)**; VS Code-style extensions next, one app at a time, each verified on a real install. Found on a real install: a marketplace entry gives a `version`, or points at a plugin inside the marketplace (its own manifest has the version), or pins a git commit (`sha`, compared as a hash); an entry that pins nothing cannot be checked offline. Refreshing the marketplaces (`claude plugin marketplace update`) is left to Claude Code, which does it itself.
5. **Skills** (interface agreed: `docs/mockups/updates-skills.png`): from plugins and from git clones done (`GitSkillUpdates`, `ItemBrowser.Updates`); from skills tools next, once a tool's lock file and update command are verified on a real install.
6. **The rest**: show the installed version and where it came from only.

## Tests
Version comparison; each source with the network replaced by a test seam (`docs/testing.md`) and installs on a made-up home; the cache keeps the last good copy; update commands built with whitelisted arguments only; the UI (mark, filter, tile, dialogs) headless. No test touches the network or runs a real updater.
