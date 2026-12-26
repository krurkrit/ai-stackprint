# Plan: languages (phase 1 tried on Windows, phases 2 to 5 built)

Mockup: `docs/mockups/language-packs.png`. What is agreed is in `decisions.md` › Languages. Delete this file when the last phase is merged.

Each phase is one Conventional commit (or PR), ends with `dotnet format`, a 0-warning build, all tests passing, and the docs updated.

## Goal
English is built in. Other languages are files the user downloads from this repository, one per locale (Français, Français (Canada), ภาษาไทย). The user picks one, or saves a copy of any of them and changes it. Anyone can add or update a language with a pull request that touches only language files; the owner approves it, and it reaches users without an app release.

## Today
- Every UI string is written in the code. A rough count (2026-12-26, capitalized literals, duplicates removed) finds about 1,600 in `src/App` and 450 in `src/Core`, about 330 of them built with `$"..."`. Some are not UI text; the real number is known only after moving them.
- `InvariantGlobalization` is on (`Directory.Build.props`), so .NET gives no culture data: the computer's language, plural rules, and month and day names must come from our own code or the language file.

## Language files
- **One kind only.** A language is one file with all its texts; what is not translated shows in English. No stacking and no order.
- **File:** `languages/<locale>.json` (`fr-CA.json`), or `<locale>.<variant>.json` for a second wording of the same locale (`th.formal.json`). It has `version` (of the format), `locale`, `name` (in the language itself), `englishName`, `authors` (GitHub names) and `strings`. Plain text only: no markup, links or code. At most 1 MB.
- **Source:** `default/strings.json`, embedded: each id with its English text, an optional note for translators, and `safety: true` on texts of dialogs that ask before something is sent, changed or deleted.
- **Ids as keys** (`projects.description`), not the English text: rewording the English would otherwise drop that text from every language, and the same English word can need two translations.
- **Placeholders** are named (`{count}`), since word order differs. **Plurals** are an object (`one`, `few`, `many`, `other`); the app has the rule for each language it accepts.
- **Dates and numbers:** number formats stay as today. Month, day and "ago" texts are ordinary strings.

## Your own copies
- Save a copy… on English or any downloaded language makes a whole copy with your name for it, in `~/.ai-stackprint/languages/yours/`, marked Yours. It is picked like any other language, but never by System.
- It has no link to GitHub: never checked, never updated, and an update of the language it came from does not change it. Texts a later app version adds show in English and are under Missing in the editor.
- The editor lists every text with its English, a search, and All, Changed and Missing. It saves as you type; ↺ puts one text back. "Changed" compares with the texts as they were when copied, so the copy keeps those too.
- Safety texts can be changed in your own copy; they are marked, with the English beside them.
- Export… writes one file, to share or for a pull request. Add from file… takes one in as Yours, after a list of what it has, its safety texts that differ, and the texts that cannot be used.

## App and file versions differ
- An id the app does not know is ignored; an id the file does not have shows English.
- A text whose placeholders do not match the app's English is not used; English shows for that text only.
- A text that changes meaning or placeholders gets a new id. A plain rewording keeps it.
- "Translated" is counted against the English of the installed app; for a language not downloaded, it is the count in the list.
- A newer format `version` than the app knows: "Needs a newer AI Stackprint", and the copy already here stays in use.

## In the app
- **Settings › Language:** one list, not grouped, by English name: System, English, every locale (Download when it is not here), then yours.
- **System** takes the computer's locale, then its language without the region (`fr-CA`, then `fr`), then English, among the ones downloaded.
- **An update** shows as a dot on Language in the Settings menu, "Update available" on its row with an Update button, and a line in the Dashboard's Updates card. Nothing is installed without that press.
- **Settings:** `language` (`system` by default, else a file's name) and `checkLanguages` (off by default, never imported).
- **A change shows at once:** pages are rebuilt. The tray menu, widget, notifications and open dialogs need their own refresh.
- **Core** returns ids and values, the UI makes the text. `logs/`, crash reports and anything written to files stay English.

## Network
Follows `ModelDataUpdate`: `api.github.com`, this repository only, size limit, validation, temporary file then move, last good copy kept on any failure.
- The list of languages (`languages/index.json`) is embedded at build, so the page needs no request. Check now, and the daily check when it is on (`If-None-Match`), read the current one, which also brings new languages.
- Download and Update read the current list first, then one file, only on that click. So an old app never downloads a language taken back since.
- The list has the commit and the SHA-256 of each file. The app asks for the file at that commit (`?ref=`), so a list not yet rebuilt after a merge still gets the version it describes; a download that does not match is not used.
- Files are kept in `~/.ai-stackprint/languages/`. Needs a `NetworkUses` row, a `TurnAllOff` line and its paragraph in `AGENTS.md`.

## From translator to user
1. **Copy, edit and export** in the app, or edit the file itself. `languages/README.md` is the guide (placeholders, plurals, tone, what is never translated).
2. **Pull request** with only `languages/<locale>.json`. Contributors never edit `index.json`, so two pull requests do not conflict there.
3. **Check** (`language-check.yml`, `pull_request` on `languages/*.json`, the check's code from `main`, read-only token, no secrets). Fails on: any other file changed, wrong form or size, control or hidden direction characters, and, in texts this pull request adds or changes, an unknown id or wrong placeholders or plural forms. The same problems in texts already in the file are warnings: the English moved on, not the translator. Reports in the run summary: changed safety texts first (English, before, now), then other changes, texts not translated, and whether the author of the pull request is in the file's `authors`. GitHub asks the owner to allow the run for a first-time contributor.
4. **Approve:** the owner first sees that Files changed has only `languages/*.json` (a pull request could change the workflow that checks it), then reads the report and merges by hand, never automatically. For a language the owner does not read, a second speaker approves the pull request first. Squash title `chore(lang): …`, so it stays out of the release notes.
5. **Publish:** after the merge an Action on `main` (`language-list.yml`) checks every file again with the code on `main` (a pull request could have changed its own check) and rebuilds `index.json` (locale, names, authors, count, size, date, commit, SHA-256). Only a broken file (not JSON, wrong form, too large, forbidden characters) is left out. Ids no longer in English and texts that no longer fit it are warnings, so removing an English text never takes languages away.

To take a language back, revert its commit: it leaves the list, and people who have it keep their copy until they remove it.

The checks are one class in Core, used by the app, the pull request check and the Action, so they cannot disagree.

## Which languages first
No source gives developer counts by language (checked: JetBrains and Stack Overflow 2025 surveys, VS Code locale docs). The order below is an inference from developers by country (GitHub Octoverse 2025, GitHub accounts, not professional developers; figures from a third-party article that cites it, not checked in GitHub's report):

| Country | GitHub accounts (2025) |
|---|---|
| United States | about 28 million |
| India | about 21.9 million |
| China | about 10.7 million |
| Brazil | about 6.9 million |
| United Kingdom | about 4.8 million |
| Japan | about 4.5 million |
| Germany | about 4.4 million |
| Indonesia | about 4.4 million |

GitHub's 2026 Octoverse reports the United States at 38.3 million and India at 32 million, and Brazil adding 3.28 million, the third most.

Anyone can add any left-to-right locale. Thai is the first, to test the whole path (the owner's example, and a hard case for layout). Proposed order for the ones we ask for: Simplified Chinese, Brazilian Portuguese, Japanese; then German, Indonesian, Spanish, Korean, Russian, French. India mostly works in English tools, so Hindi is lower priority.

**To check before choosing:** install counts of the Language Pack extensions on the VS Code Marketplace and Open VSX, sorted by installs: the best measure of which UI languages developers switch to.

## Phases
1. **Try the risky parts** (tried 2026-12-26 on Windows, headless with the app's theme; throwaway code, not kept):
   - **Thai line breaks need work.** Avalonia does not know Thai words: a line ends at a space or in the middle of a word. A zero-width space (U+200B) between words is not enough with the app's font: Inter has no Thai, each word becomes its own run in a fallback font, and 58 of 74 line ends were still inside a word. With the breaks and a font that has Thai set directly (Leelawadee UI, Tahoma) none of 83 and 93 was. So a language needs its own font per OS, and Thai files need word breaks. The translator adds them (the check warns where a long run has none); an Action that adds them would rewrite the translators' files.
   - **Marks above and below** are not cut at 12 and 14 px, in buttons, text boxes and titles, and a line is as tall as in English.
   - **The computer's language:** `CultureInfo` is empty, as expected; Windows' `GetUserPreferredUILanguages` gives it.
   - **Speed:** a lookup among 2,000 texts takes about 15 ns.
   - **Not tried:** the tray menu and widget, macOS and Linux (their language call and Thai font), Chinese and Japanese.
2. **Mechanism (done):** `default/strings.json`, the lookup (`Texts`, `T`), plurals (`PluralRules`), the font per language (`LanguageFonts`, Thai so far; on macOS and Linux not tried), the file checks (`LanguageFile`, `LanguageChecks`), and a test that fails on hard-coded text in pages already moved (`HardCodedTextTests`). The Projects page is moved as the first one. No visible change; nothing loads a language file yet.
3. **Move the texts (done)** (steps in `recipes.md`), a page at a time, shared widgets first; Core texts become ids. The largest phase.
   - **Done:** the shared controls (filter bars and their labels, levels, columns, categories, header and search help, tags, dialogs, toasts, dates), the Projects, Servers, Hooks, Permissions, History, Health, Plugins, Skills, Commands, Agents, Apps, Dashboard, Agents sync, Usage, Models and Logs pages, the log viewer, the limits cards, every Settings page, the side menu, the title bar, search, the tray, the widget, notifications, a project's page, with the page of one item and the dialogs that add, remove and update a plugin or skill. `OtherLanguageTests` shows them in a made-up language.
   - **Done in Core** (as `Phrase`): findings and checks, notes on instruction files, permissions, hooks, servers, keys, Claude Code settings and effort, how each app reads its files, live limits, alerts, the widget and tray lines, Settings › Network, updates, the plugin and skill managers, sync, restore, import, the config editor, what a rescan found, and the names of fixed sets (providers, routes, font settings, session agents).
   - **Stays English:** what `apps.json` says (an app's notes, a key's label, `KeySource.Missing`, `.Overrides`), what `credits.json` says a project is used for, logs, exports, crash reports and what History records.
4. **Settings › Language (done)** with your own copies (Save a copy…, the editor, Export…, Add from file…).
   - **Left for later:** System shows English until languages can be downloaded (phase 6). A language is chosen in Save a copy… since phase 5.
5. **GitHub side (built):** `languages/`, the guide (`languages/README.md`), the check (`language-check.yml`) and the list (`language-list.yml`), both with `tools/Languages`; a language chosen in Save a copy….
   - **Not tried yet:** the first real pull request, and one from a fork by a first-time contributor.
6. **Download:** Download, Update, the daily check with its marks, the Network row.

Right-to-left languages (Arabic, Hebrew) need layout work (`FlowDirection`) and are refused by the check until then.

## Tests
- Fallback to English, unknown ids, wrong placeholders, plural rules per language, what System picks.
- The checks: one bad file per rule. No file in `languages/` is broken (warnings are allowed). A retired id only warns, and the app skips that text.
- Every id in the code exists in `strings.json`, and none is unused.
- A copy is never in a check or an update, and an update of its source does not change it.
- Download with the network replaced: damaged, too large, wrong hash, a list older than the file, newer format, no answer; the last good copy stays.
- Headless UI with a made-up long language to catch clipping, and Thai lines that end only between words.
