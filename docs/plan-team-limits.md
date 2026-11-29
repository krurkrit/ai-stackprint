# Plan: see a team's limits (sign in and share readings)

Not started. Written 2026-11-28. Nothing is decided yet: the decisions below come first, then mockups (`docs/mockups/`), then `decisions.md`. Delete this file when the last phase is merged.

## What was asked, and what this plan does instead
Asked: sign in (Google or another provider) and use a friend's remaining quota when they share it.

**Using someone else's quota with their sign-in is account sharing.** Anthropic's consumer terms say you may not share your account login, API key or credentials, or make your account available to anyone else; OpenAI's terms say the same. Accounts can be suspended for it, for both people. It would also break this app's own rule: tokens stay in memory on the machine they belong to, never sent anywhere. So this plan never sends, stores or uses anyone else's token.

What a team can do within the rules:
1. **See who has room.** Each member shares only their readings (percent used per window, reset time, plan name). You see "Ana: Claude Code weekly 20 %, resets Tue 09:00" and ask Ana to run the work.
2. **Hand a task over.** Send the task (a session exported as Markdown or a plan file: `SessionExport` exists) to a friend, who runs it on their own account.
3. **Pool quota the supported way.** Team and business plans (Claude Team or Enterprise, ChatGPT Business, Copilot Business) and API organizations share billing officially. Where a provider exposes an organization's quota, the app can show it (to verify per provider).

## Rules to add to `AGENTS.md` if built
- Off by default; joining a team is the user's confirmation, after a preview of exactly what is shared.
- Shared: app, plan name, window names, percent used, reset times, reading time, a display name. Never tokens, emails, prompts, files, paths or project names.
- Leaving a team deletes the member's shared file; nothing else of theirs is kept.

## How readings travel: two options
- **A. A shared folder, no server of ours (recommended first).** Members pick one folder that a sync service they already use keeps in step (Google Drive, OneDrive, Dropbox, or a private Git repository). Each member's app writes `readings/<member>.json` there after each reading and reads the others'. Sign-in is the sync service's own, so "sign in with Google" is Google Drive's. Nothing to host, nothing of ours that can leak.
- **B. A hosted service with sign-in** (Google, GitHub or Microsoft through the browser, OAuth with PKCE). Needs a server, its costs, a privacy policy, account deletion and abuse handling. Only if A is not enough.

## Decisions needed
1. Is "see who has room" plus "hand over a task" what is wanted, given that using the quota itself cannot be done within the terms?
2. A (shared folder) or B (hosted service).
3. Display names: free text per member.
4. Encrypt shared files with a team key (a passphrase), or rely on the folder's own access control.

## To verify before building
- Current wording of the providers' terms for Claude (consumer and Team), ChatGPT and Copilot, before any text in the app describes them.
- Which providers expose an organization's quota to a member, and how.

## Phases (order to be confirmed)
1. **Decide and mock up:** the team panel (members, their windows, reset times, how old each reading is), join and leave, the preview of what is shared.
2. **Manual:** export my readings to a file, import a friend's (no sync yet). Proves the format and the panel.
3. **Shared folder sync** (option A).
4. **Hand over a task:** send a session or plan as a file from the log viewer.
5. **Organization quota** where a provider shows it.

## Tests
- The shared file holds only the listed fields (a test fails on any other field), join and leave, stale readings shown as old, a broken or foreign file ignored, the panel headless; the folder replaced by a temp folder.

## Sources
- Anthropic consumer terms: https://www.anthropic.com/legal/consumer-terms
- OpenAI terms of use: https://openai.com/policies/terms-of-use/
