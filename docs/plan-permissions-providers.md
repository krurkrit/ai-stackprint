# Plan: permissions, providers, tags and own-change history (later)

Phases 1 (Permissions) and 5 (History of the app's own changes, `docs/mockups/change-history.png`, `decisions.md` › History) are built; phase 3 (keys and sign-in) is built (`docs/mockups/api-keys.png`, `decisions.md` › Keys and sign-in); phase 4 (tags) is built (`docs/mockups/tags.png`, `decisions.md` › Tags); phase 2 (providers) is built without its Provider filter on Apps and Usage (`docs/mockups/providers.png`, `decisions.md` › Providers): that filter is all that is left. Nothing here is decided yet: each page is designed first (mockups in `docs/mockups/`, then `decisions.md`), then built. Delete this file when the last phase is merged.

Each phase is one Conventional commit (or PR), ends with `dotnet format`, a 0-warning build, all tests passing, and the docs updated.

## Goal
Fill the gaps an LLM gateway would cover (guardrails, providers, keys, tags, audit) with what can be read on this machine, without becoming a gateway: no proxy, no server, no users or teams.

Already covered, not part of this plan: agents (Agents page), request log (Logs and the session viewer), analytics, price and cache tokens (Usage, Dashboard, Models).

## Rules that apply (from `AGENTS.md`)
- The scanner stays read-only; a new config format is data in `default/apps.json` or a reader in its list, no per-app `if` in `Scanner`.
- Nothing is sent: every phase is offline.
- Secret values are never shown, logged, saved or exported (same as `ConfigChecks`).
- New settings in `default/settings.json`; remembered values that are not preferences in `UiState`.

## Phases (order to be confirmed)
1. **Permissions (guardrails).** A page listing, per app and level, what the agent may do without asking: allow / deny / ask rules, sandbox and approval mode, default mode (`bypassPermissions`), and the hooks that guard tool calls. Filters by app, level and risk; a row opens the config file in `CodeView`. Health keeps its findings and links to the rule.
   - To verify per app: where each keeps its rules (Claude Code `permissions` in settings files; Codex `approval_policy` and `sandbox_mode` in `config.toml`; Gemini CLI, Cursor, OpenCode and others to check). Undocumented locations get a `notes` field.
2. **Providers.** Built 2026-12-20 as Models › Providers and an app's Provider card; the Provider filter on Apps and Usage is left (Usage has no filter bar yet, and Apps would need each app's providers without reading its logs). Group apps and models by provider (Anthropic, OpenAI, Google, local runtimes such as Ollama): which apps use which provider, from the model names in config files and logs (`ModelCatalog.InfoKey`) and each app's base-URL settings. A provider filter on Apps, Models and Usage.
3. **API keys (presence only).** Per app: whether a key is set, where (environment variable name, config file, keychain entry name), never the value. Read-only; Health already flags keys in plain text.
4. **Tags.** Your own labels on skills, plugins, servers and projects, kept in `~/.ai-stackprint` (data, exported with Projects), a tag filter on each list. Found again after a rescan with `ItemBrowser.Same`.
5. **Own-change history (audit).** Built 2026-12-19 as the History page (see `decisions.md` › History and `architecture.md` › History). A list of what AI Stackprint itself changed: skills removed, plugins changed, configs saved, logs moved to the Trash, imports, with time and backup path, from the managers that already make these changes (`SkillManager`, `PluginManager`, `ConfigEditor`, `LogTrash`, `DataImport`). Other apps' activity stays in Logs.

## Not planned
Users, teams and a request proxy: the app is single-user and offline. Team sharing of limits is its own plan (`plan-team-limits.md`).

## Tests
Core: a reader per permissions format and provider source on made-up config files (`TestHome`), key detection never returning a value, tag storage round trip, history entries written by each manager. App: each new page in `PagesTests` and the screenshot run.
