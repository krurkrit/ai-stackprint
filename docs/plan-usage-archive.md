# Plan: usage kept by the app (usage archive)

Not started. Written 2026-11-28. Nothing is decided yet: the decisions below come first, then mockups (`docs/mockups/`), then `decisions.md`. Delete this file when the last phase is merged.

Each phase is one Conventional commit (or PR), ends with `dotnet format`, a 0-warning build, all tests passing, and the docs updated.

## Goal
Usage history that does not depend on the tools keeping their files:
1. **Tools delete their own logs.** Claude Code removes session transcripts older than `cleanupPeriodDays` (30 by default) when it starts, so the Usage page loses everything older than a month. The app keeps the counts itself.
2. **Tools with no usage files.** Cursor, Gemini CLI and GitHub Copilot keep no token counts on the machine; only their live limit readings exist. The app keeps those readings as a history.

## What exists today
- Token usage is read from session logs: Claude Code (`claude-session`), Codex CLI (`codex-session`); OpenCode's database: to verify. `UsageStats` reads the files each time; prices are applied when shown (`ModelCatalog`).
- Live limits for Claude Code, Codex CLI, Cursor, Gemini CLI and GitHub Copilot (`LimitProviders`). Every reading is appended to `cache/limits/YYYY-MM.jsonl`, kept 90 days (`LimitHistory`).

## Rules that apply (from `AGENTS.md`)
- Nothing leaves the machine: the archive is a file in `~/.ai-stackprint`, written by the app, read only by the app.
- Counts only, never content: dates, app, model, token counts, replies, web searches. No prompts, file names, paths or project names (to decide: project name per day, see below).
- The scanner stays read-only: the archive is the app's own data, not a change to the tools' files.

## Design
- **Store** (`UsageArchive`, Core): `usage/YYYY-MM.jsonl`, one row per day, app, model and price bucket (`UsageBucket`: tier, fast, US-only, 1-hour cache), with the token counts and reply count. Writing a day replaces that day's rows for that app, so reading the logs again never counts twice.
- **When it writes:** after each usage read (Usage page, app page, the tray's refresh), for days the logs still cover. Today's row is rewritten until the day ends.
- **Reading:** the Usage page and the app page's Usage card merge the two: days the logs still cover come from the logs, older days from the archive. A small "kept by AI Stackprint" note marks archived days.
- **Readings history** (apps without usage files): the daily highest percent of each window, from `cache/limits`. On the Usage page these apps show "percent of plan per day" instead of tokens. Where a provider's answer carries counts (Copilot premium requests used of allowed, Cursor requests: to verify), those are kept too.
- **Retention:** a setting `usageArchiveMonths` (default to decide: 24, or 0 = keep everything). The limit readings move to the same retention (today 90 days).
- **Health hint:** Claude Code's `cleanupPeriodDays` at its default: a Health item says transcripts older than 30 days are deleted by Claude Code and that the archive keeps counts only; a button raises the setting through `ConfigEditor` (backup first, confirm dialog).

## Decisions needed
1. On by default? It writes only counts on this machine; turning it off deletes nothing already kept (or asks).
2. Keep a project name per day (useful: usage per project; a little more personal), or app and model only.
3. Retention default.
4. Export and import: include the archive in `DataExport` (it is the user's history) or not.

## To verify before building
- OpenCode: whether its database holds token counts per reply.
- What Cursor's `usage-summary`, Copilot's `copilot_internal/user` and Gemini's quota answers hold besides percents (counts, plan allowance).
- Claude Code: that `cleanupPeriodDays` is still the setting name and how `0` behaves (reports differ).

## Phases (order to be confirmed)
1. **Decide and mock up:** the archived-days note, the readings view for Cursor, Gemini and Copilot, the Health item, the setting.
2. **Core store:** `UsageArchive` with day replace, retention and tests (append, replace, month files, a broken line skipped).
3. **Claude Code and Codex:** write after each usage read; the Usage page and card merge logs and archive.
4. **Readings history** for Cursor, Gemini CLI and Copilot on the Usage page; `LimitHistory` retention follows the setting.
5. **Health hint** for `cleanupPeriodDays`.
6. **Later, if wanted:** usage of API-key accounts from the provider's own usage API with the user's admin key (Anthropic, OpenAI), under the Benchmarks key rules (off until the key is saved, once a day, only that host). Endpoints to verify.

## Tests
- The store (day replace, months, retention, broken lines), the merge (log days win, archive fills older days, no double count), the readings view, the Health item and its config change with the backup; everything on a `FakeHome` with dated files.
