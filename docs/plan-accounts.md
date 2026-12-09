# Plan: several accounts on one machine

Partly done (2026-12-09): "Add account" on the Plan & limits card of Claude Code and Codex (limits, email, alerts, widget; keys `app@name`, `Settings.LimitAccounts`, `LimitAccounts`). Everything else below (usage, skills, plugins, logs per account, detection, apps.json `homeEnv`) is not started. Written 2026-11-28. Nothing is decided yet: the decisions below come first, then mockups (`docs/mockups/`), then `decisions.md`. Delete this file when the last phase is merged.

Each phase is one Conventional commit (or PR), ends with `dotnet format`, a 0-warning build, all tests passing, and the docs updated.

## What "separate users" can mean
1. **Several people, each with their own computer login.** Already separate: the data folder is `~/.ai-stackprint` per user, one copy of the app runs per user (`SingleInstance`), the login entry is per user, and the installer installs per user. Nothing to build.
2. **One computer login, several accounts of a tool** (work and personal Claude subscriptions, two ChatGPT plans). The tools support it with a second config folder: Claude Code with `CLAUDE_CONFIG_DIR`, Codex CLI with `CODEX_HOME` (each folder has its own sign-in, settings, history and plugins). The app reads only the folder its own environment names, or the default, so a second account is invisible. **This plan is about this case.**
3. **Two people sharing one computer login.** Same as case 2: each person is an account.

## Goal
Every account of a tool shows on its own: its limits, usage, skills, plugins, settings and logs, and the tray, widget and alerts name the account ("Claude Code · Work").

## Rules that apply (from `AGENTS.md`)
- Data, not per-app branches: `default/apps.json` says which environment variable moves an app's home and what its default home is.
- Live limits per account: each account is its own switch with the consent dialog, its own call per refresh interval, its token in memory only, read from that account's folder.
- The scanner stays read-only; the app never signs in or out of an account (the tool's own `login` does that).

## Design
- **apps.json:** `homeEnv` (`CLAUDE_CONFIG_DIR`, `CODEX_HOME`) and `home` (`~/.claude`, `~/.codex`). Paths in the app's lists that start with the home are read under each account's folder instead.
- **Accounts** (settings, `accounts`): per app, a name and a folder. The default account is the default home (or the folder the environment variable names). Add account: pick a folder; the app checks it looks like that tool's home (a settings or credentials file), like Add app does.
- **Detection (offer, not add):** folders next to the default that look like a second home (`~/.claude-*`, `~/.codex-*` with a credentials or settings file) are offered once: "Found a second Claude Code folder: add it as an account?".
- **Where accounts show:**
  - App page: an account switch at the top when there is more than one; every card reads that account.
  - Usage page: an Account column and filter.
  - Limits: one row per account in the Plan & limits card, the tray tooltip and menu line, the widget (its settings list accounts under the app) and alerts.
  - Skills, plugins and config files: the level column says User · Work.
- **Keys:** limits, history, alerts sent and widget choices are keyed `app` or `app@account`, so the default account keeps today's keys.

## Decisions needed
1. Accounts per app in Settings › Apps, or a page of their own.
2. Whether to offer detected folders, or only add by hand.
3. Account names: free text, or taken from the account's email in its credentials (more personal; never shown in a screenshot or export by default).

## To verify before building
- Which other tools move their home with an environment variable (Gemini CLI, Qwen Code, OpenCode, Copilot CLI): from each tool's docs; mark unknowns with `notes`.
- Claude Code: that `CLAUDE_CONFIG_DIR` moves everything the app reads (credentials, projects, plugins), and which files stay in `~/` (for example `~/.claude.json`).
- Codex: that two homes never share its SQLite state (reported: do not link them).

## Phases (order to be confirmed)
1. **Decide and mock up:** the account switch, Add account, the rows in limits, widget and Usage.
2. **Data:** `homeEnv` and `home` in `apps.json` (Claude Code, Codex CLI first), `accounts` setting, key scheme, tests.
3. **Scanner and pages:** skills, plugins, config files and logs per account.
4. **Live limits and history per account,** with consent per account.
5. **Usage per account** (with the usage archive if it is built first).
6. **Tray, widget and alerts per account.**

## Tests
- Paths resolved under each account's home, the key scheme (default account keeps today's keys), detection, limits per account with the network seam, the widget and tray rows, all on a `FakeHome` with two homes.
