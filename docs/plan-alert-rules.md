# Plan: alert rules the user can change

Written 2026-12-05. Mockup: `docs/mockups/alert-rules.png` (from `alert-rules.html`). Agreed; phases 1–3 built 2026-12-05, phase 4 ("Alert me…" on the limits card, the sign-in event) built 2026-12-19 (mockup `docs/mockups/alert-me.png`, `decisions.md` › Tray, widget and alerts); of phase 5, rules per account were built 2026-12-26. The agreed rules are meant to move to `decisions.md` › Tray, widget and alerts, and this file is deleted after the last phase is merged.

Each phase is one Conventional commit (or PR), ends with `dotnet format`, a 0-warning build, all tests passing, and the docs updated.

## Goal
Today there are four fixed alerts (`AlertKind`: short window nearly full, runs out early, reset, usage left). Each has one global threshold in Settings › Tray › Alerts and applies to every app the same way. Users ask for:
1. **Their own thresholds per app**: an alert at 60 % for Claude Code's 5-hour window but not for Codex.
2. **More than one alert of a kind**: 50 %, 80 % and 95 %.
3. **Conditions on the pace, over time, combined**. The two rules asked for (2026-12-05):
   - *Burst*: use more than 20 points over the 5-hour pace line for the last 5 minutes, and at this rate the weekly limit is reached within 15 minutes; send it once.
   - *Under-use*: once 20 % of the week has passed, the forecast says less than 50 % of the weekly limit will be used by the reset.
4. **A reminder in the alert**: "switch to Sonnet for the rest of the window".
5. **Turning off one alert for one app** without turning it off for all.
6. **Active hours** (asked 2026-12-05): no alerts in a period, e.g. **not between 22:00 and 08:00** (quiet hours), for all rules or one rule.
7. **Changed default rules** (asked 2026-12-05): see Default rules.

## What exists today
- `LimitAlerts.Check` (Core, pure) runs after each reading, with the keys already sent (`UiState.AlertsSent`, dropped after 8 days) and the pause (`UiState.AlertsPausedUntil`).
- Settings: `alertsEnabled`, `alertShortAt` (`[80, 95]`), `alertEarlyHours` (12), `alertReset` (true), `alertLeftHours` (24), `alertLeftPercent` (25).
- `LimitPacing.Compute`: the even pace, the recent pace (last 24 h of readings), `FullAt`, `LeftAtReset`, and the 5-hour window inside the weekly one. Readings are kept in `LimitHistory` (`cache/limits`).
- UI: the Alerts card in Settings › Tray (`LimitsView.Tray.AlertsCard`). Delivery: `Notifier` (Windows toast; `AlertPopup` elsewhere).

## Which apps it works for
5 of the 46 known apps have live limits. Pace conditions need a window with a known length and reset: today only **Claude Code** and **Codex CLI** (5-hour and Weekly). Copilot (monthly premium requests) could join once `LimitPacing.Length` knows "monthly"; Gemini CLI (per-model quotas) and Cursor (no reset time) only get "Used" and the events. The dialog lists only the windows an app's readings have.

## Rules that apply (from `AGENTS.md`)
- Alerts go only to this computer's notifications. A rule's name and note are plain text in `settings.json` and are never sent anywhere.
- Rules only read data the app already has (readings and `LimitHistory`). A rule never adds a network call, never changes the refresh interval and never turns live limits on.
- Defaults are written only in `default/settings.json`; the user's file holds only changes.
- Before 1.0 settings may change structure: the five `alert*` threshold keys are dropped on load (`SettingsStore._obsoleteKeys`). The user's changed values are turned into rules once (see Settings).

## Design

### A rule
**When** its **conditions** are true (a tree of AND / OR groups, see Groups) **for** an app (or all apps), send an alert **once** per window. Plus a **name** (the alert's title), a **note** and **sound**. Two **events** (the limit resets, sign-in needed) are rules with no conditions; only the reset is a default rule.

A **condition** is: a **measure** of a **window**, **above** or **below** a value, optionally **for at least M minutes**.

| Measure (`AlertMeasure`) | Of a window | Unit | Notes |
|---|---|---|---|
| `used` | any | % used now | may list several values (`80, 95`): one alert per value reached, the highest only when several are crossed in one reading |
| `overPace` | any with a known length | points over the even pace (0 % at the window's start, 100 % at its reset), or `%` over it (used ÷ even − 1) | the 5-hour pace line is the 5-hour window's even pace |
| `fullIn` | any with a known length | minutes until 100 % at the **current rate** | the rate is the rise over the last 30 min of readings (at least 2 readings 10 min apart); no rise = never full |
| `fullBeforeReset` | long | hours between the forecast full and the reset | at the **recent pace** (24 h), as the pace chart; today's "runs out early" |
| `forecastAtReset` | long | % used at the reset, at the recent pace | `LimitPace`: 100 − `LeftAtReset` |
| `elapsed` | any with a known length | % of the window passed, or hours since it started | a guard: "after 20 % of the week" |
| `untilReset` | any with a reset | hours until the reset | "except the last 5 hours of the week" |
| `fullAtShortPace` | long | hours between the time the long window would be full **at the 5-hour pace** and its reset; never full before the reset = 0 | the pace chart's 5-hour pace line: every 5-hour window from now used in full. Needs the 5-hour window's share of the weekly one (`LimitPacing`: known once the 5-hour window has risen 10 %); unknown until then |

- **For at least M minutes** (0–120): every reading in the last M minutes met the condition, and the earliest of them is at least M minutes old. One reading that does not meet it starts the count again. Readings come once per refresh interval (1 min by default), so "5 minutes" is 5 to 6 minutes. Only `used`, `overPace` and `fullIn` offer it.
- **Groups (AND / OR, nested)**: a rule's conditions are a group; a group holds conditions and other groups, joined by **one** operator, AND or OR (`{"all": [...]}` / `{"any": [...]}`). One operator per group keeps the order of evaluation explicit: `A or B and C` cannot be written, it is either `A or (B and C)` or `(A or B) and C`. Example asked for (2026-12-05): `1 OR (2 AND 3) OR 4` is `{"any": [c1, {"all": [c2, c3]}, c4]}`.
  - Up to 3 levels (the rule's group, a group in it, a group in that) and 8 conditions per rule. An empty group, or a group with one item, is simplified on save.
  - A condition whose value is unknown (window missing, too few readings) is false; NOT is not offered (each measure has above and below instead).
  - The alert's text lists the conditions of the branch that made it true (for `1 OR (2 AND 3) OR 4`: condition 1, or conditions 2 and 3, or 4), not every condition.
  - `used` and `elapsed` may list several values (`80, 95`; `20, 50`): one alert per value reached, the highest only when several are reached in one reading. One such condition per AND group. The key holds the branch that fired and its value, so in `A OR (B AND C)` each branch and each value counts once on its own.
- **For**: "All apps" or one app with live limits on (or one account: `app@account`). A rule for one app made from an "All apps" rule (Edit, then For: Claude Code, makes a copy with `"overrides": "<id>"`) **replaces** that rule for that app; other All-apps rules still apply. The row says "replaces … for Claude Code".
- **Once**: `window` (default: once per reset of the rule's first window), `day`, or `again` (re-armed once the conditions have been false for 30 min). The key is `rule|{ruleId}|{appId}|{window}|{resetHour}|{value}` (`day`: the date instead of the reset). Editing a rule keeps its id, so it does not fire again in a window it already alerted in; changing its values does (the value is in the key).
- **Name**: the alert's title, `{App}: {name}`; generated from the first condition until the user types one ("weekly full within 15 min"). The **text** is generated: each condition's window with its value now (`5-hour 74 % (pace 49 %) for 6 min · Weekly full about 14:20 at this rate`), then the note. The default rules have their own titles and texts (see Default rules).
- **Note**: plain text, 80 characters at most. **Sound**: on by default; off makes the toast silent.
- **Active hours** (a guard): see below.
- **Limits**: 20 rules at most; values clamped to their ranges on load; an unknown measure or kind is dropped on load with a line in the log.

### Active hours (a guard)
- **All alerts**: in the Alerts card, "Send alerts" **any time** (default), **only between** or **not between** two times (`HH:mm`, local time; the end may be after midnight: 22:00–08:00), on **every day**, **weekdays**, **weekends** or chosen days (the day the period starts counts: Friday 22:00–08:00 runs into Saturday).
- **One rule**: "Hours: as all alerts" (default) or its own hours, set the same way. A rule's own hours replace the global ones for that rule.
- Outside its hours an alert is **skipped, not held back** (decided 2026-12-05): at 08:00 nothing from the night is sent. Only what comes due after 08:00 sends (the next value, e.g. 95 % after the night reached 80 %, or the next window).
- **Muted means not checked** (Pause works the same way; decided 2026-12-05): while alerts are muted (outside active hours, or paused), readings still come and are kept (widget, tray, pace history), but rules are not checked. The first reading after the mute ends runs one **silent check**: everything due then is marked sent and not shown. Readings after it are checked as usual. No timer is needed: the next reading (within the refresh interval) does it, and with no reading there is nothing to check.
  - The silent check is what makes it a skip: without it, the night's conditions still true at 08:00 would send then, and a reset at 03:00 would look new (the check compares with the last reading it saw, from before 22:00). It is the normal check with its result dropped: one code path, the caller only decides whether to show.
  - "For M minutes" is worked out from the kept readings, so it needs no checks at night: one completed at 07:58 is due at the silent check (skipped), one completed at 08:03 sends.
  - Something true at 03:00 but no longer at 08:00 is not marked, so if it comes back later in the same window it sends then. (Checking all night would have marked it at 03:00 and kept it quiet for the rest of the window.)
  - Today Pause checks and marks during the pause (`LimitAlerts.Check`); phase 1 changes it to this.
- With the window open, alerts follow the same hours. "Pause for 1 hour" still applies on top.
- Asked for: **not between 22:00 and 08:00, every day**: `{ "mode": "not", "from": "22:00", "to": "08:00" }`. Shown in the mockup.
- Settings: `alertHours: { "mode": "always" | "only" | "not", "from": "22:00", "to": "08:00", "days": [1,2,3,4,5,6,0] }`, the same object as `hours` on a rule.

### Windows that differ between apps
- **Each app is checked with its own windows.** An "All apps" rule is checked once per app, with that app's own 5-hour and weekly windows: their own start, reset, even-pace line, time passed and forecast. Apps whose weeks start at different times get their alerts at different times; nothing is shared or aligned between apps. Inside one app the 5-hour and weekly windows are not aligned either: each condition uses its own window's start and reset.
- **Once per window is per app**: the key holds the app and that app's reset rounded to the hour, so Claude Code's week and Codex's week each allow one alert. A reset that moves by more than an hour (a Codex reset redeemed) is a new window and allows a new alert.
- **A window the app does not have** (only weekly, no 5-hour): conditions on it are unknown, so false. In an AND group that makes the group false; in an OR group the other items still count. So "Burning fast" (5-hour AND weekly) never fires for a weekly-only app, while "Slow down" (`1 OR (2 AND 3) OR 4`) still fires on 1 or 4.
  - The rule row and the dialog show it: "Can fire for: Claude Code, Codex CLI · never for Gemini CLI (no 5-hour window)", from the windows each app reported in the last 8 days.
  - Per condition, "If the app has no such window": **false** (default) or **skip** (the condition is left out of its group for that app; a group left empty is left out too). Skip lets one rule serve both kinds of app ("Burning fast" becomes "weekly full within 15 min" for a weekly-only app), at the cost of a broader rule there.
  - `once: "5-hour"` on an app with no 5-hour window falls back to once a day.
- `Short` / `Long` windows adapt instead of naming one: `Long` is the app's longest window (weekly, or monthly for Copilot once known); `Short` is any window under a day, absent for a weekly-only app.

### The two asked-for rules
```jsonc
{ "id": "r3f9a1c", "on": true, "name": "burning fast", "app": "claude-code", "once": "Weekly",
  "if": { "all": [ { "measure": "overPace", "window": "5-hour", "above": 20, "unit": "points", "for": 5 },
                   { "measure": "fullIn",   "window": "Weekly", "below": 15 } ] } },
{ "id": "r7b20de", "on": true, "name": "weekly under-used", "app": "*", "once": "Weekly",
  "if": { "all": [ { "measure": "elapsed",         "window": "Weekly", "above": 20, "unit": "%" },
                   { "measure": "forecastAtReset", "window": "Weekly", "below": 50 } ] } },
// 1 OR (2 AND 3) OR 4 (drawn in the mockup)
{ "id": "r5c11e0", "on": true, "name": "slow down", "app": "*", "once": "Weekly",
  "if": { "any": [ { "measure": "used", "window": "Weekly", "above": 90 },
                   { "all": [ { "measure": "overPace", "window": "5-hour", "above": 20, "unit": "points", "for": 5 },
                              { "measure": "fullIn",   "window": "Weekly", "below": 15 } ] },
                   { "measure": "fullBeforeReset", "window": "Weekly", "above": 12 } ] } }
```
- `once` names the window whose reset re-arms the rule (`"Weekly"`, `"5-hour"`), or `"day"` / `"again"`.
- Burst, as read: both at once. With an OR group either one alerts; or make them two rules. `once: window` sends it at most once per weekly window (the first condition's window is 5-hour, so with `window` it could come once per 5-hour window: the dialog's "Once per" names the window to use).
- Under-use: from about 1 d 10 h into the week. The forecast uses the recent pace (last 24 h), so a quiet day after a busy one sends it; a value of `forecastAtReset` that rises back over 50 % sends nothing more.

### Default rules (changed 2026-12-05)
Four rules, all on, all apps. The sign-in rule is not a default (it can still be added: the `signIn` event).

| # | id | Conditions | Once | Before |
|---|---|---|---|---|
| 1 | `short` | Short `used` reaches 80, 95 AND Long `fullBeforeReset` above 1 h | per short window and value | the short window over its own pace, not the long window |
| 2 | `early` | Long `fullBeforeReset` above **6 h** AND Long `overPace` above 0 AND Long `elapsed` above 24 h | per day | 12 h |
| 3 | `left` | **any of**: (Long `elapsed` reaches 20, 50 % AND Long `forecastAtReset` below 50) OR (Long `fullAtShortPace` below 2 h AND Long `untilReset` above 5 h) | per long window, branch and value | 24 h before the reset with more than 25 % left |
| 4 | `reset` | event: the long window resets | per long window | same |

- **1, Short window nearly full**: the short window reaching 80 % or 95 % alerts only when the long window would also run out at least 1 h before its reset at the recent pace, so a full 5-hour window in a week with room to spare says nothing. Text: `{App}: 5-hour limit at 80%` / `It resets at 15:40. At this pace the weekly limit is reached Sat 21:00, 11 h before its reset.`
- **2, Runs out early**: today's rule at 6 h instead of 12 h.
- **3, Usage left**, two branches:
  - (a) after 20 % and again after 50 % of the week, when the forecast at the reset is under 50 %: `{App}: weekly limit under-used` / `30% of the week has passed. At this pace about 38% is used by Mon 09:00; you can use about 14% a day.`
  - (b) when even using every 5-hour window in full would not fill the weekly limit until less than 2 h before its reset (or not at all), outside the last 5 hours of the week: `{App}: room to use more` / `Using every 5-hour window in full, the weekly limit is reached Mon 08:10, 50 min before its reset.` (or `…is not reached before its reset.`)
  - (b) needs the 5-hour window's share of the weekly one; until it is known (a 10 % rise of the 5-hour window in the last 28 days) only (a) can send.
- **4, Limit resets**: unchanged.

```jsonc
"alertRules": [
  { "id": "short", "name": "Short window nearly full", "app": "*", "once": "short",
    "if": { "all": [ { "measure": "used", "window": "short", "above": [80, 95] },
                     { "measure": "fullBeforeReset", "window": "long", "above": 1 } ] } },
  { "id": "early", "name": "Runs out early", "app": "*", "once": "day",
    "if": { "all": [ { "measure": "fullBeforeReset", "window": "long", "above": 6 },
                     { "measure": "overPace", "window": "long", "above": 0, "unit": "points" },
                     { "measure": "elapsed", "window": "long", "above": 24, "unit": "h" } ] } },
  { "id": "left", "name": "Usage left", "app": "*", "once": "long",
    "if": { "any": [ { "all": [ { "measure": "elapsed", "window": "long", "above": [20, 50], "unit": "%" },
                                { "measure": "forecastAtReset", "window": "long", "below": 50 } ] },
                     { "all": [ { "measure": "fullAtShortPace", "window": "long", "below": 2 },
                                { "measure": "untilReset", "window": "long", "above": 5 } ] } ] } },
  { "id": "reset", "name": "Limit resets", "app": "*", "once": "long", "event": "resets", "window": "long" }
]
```

"Short" and "long" in defaults mean "any window under a day" and "the longest window" (`"window": "short"` / `"long"`), so they work for each app's own windows.

### Settings
- `alertRules` (a list, the defaults above, in `default/settings.json` with a comment per field) replaces `alertShortAt`, `alertEarlyHours`, `alertReset`, `alertLeftHours`, `alertLeftPercent`. Once the user changes a rule, the whole list is in their file (like `widgetShow`). "Restore the default rules…" asks first and removes the key.
- **Migration (once, phase 1):** old keys in the user's file become the default rules with those values, then they are dropped: `alertShortAt` → rule 1's percents (`[]`: off), `alertEarlyHours` → rule 2's hours (`0`: off), `alertReset` → rule 4 on or off. `alertLeftHours` and `alertLeftPercent` have no place in the new rule 3 and are dropped.
- Export and import: `alertRules` is a preference, exported like the others; import shows the rules in the preview.

### Evaluation (`AlertRules`, Core, replaces `LimitAlerts`)
- `AlertRules.Check(appId, app, snapshot, history, rules, sent, pausedUntil, nowLocal, nowUtc, out changed)`: same pause, key-keeping and "skip, not queue" behavior as today.
- Each measure is a small class (`IAlertMeasure`, one per measure, in `AlertMeasures.All`), like `IContextRule`: no `switch` on the measure in `Check`. A measure gets the window's readings (last 8 days, in memory) and returns a value or "unknown" (window missing, no reset, too few readings); an unknown value never meets a condition.
- `fullIn` needs the current rate: `LimitRate.Recent(readings, window, 30 min)`, new and tested. Percents are whole numbers, so a weekly window rises 1 point per several readings: the rate is the rise from the first to the last reading of the 30 min, not between neighbours.
- Tests (`AlertRulesTests`): each measure at, under and over its value; `for` minutes (met, broken by one reading, too new); groups (AND, OR, `1 OR (2 AND 3) OR 4` with each branch true alone, unknown values as false, the 3-level and 8-condition limits on load, the branch named in the text); the two asked-for rules on recorded reading sequences; once per window / day / again; app rule replacing its All-apps rule; pause; active hours (only / not between, across midnight, chosen days, a rule's own hours over the global ones, no check while muted, the silent check at the first reading after the mute (marks, shows nothing), something true only during the mute sending if it comes back later; Pause the same); the four default rules on recorded reading sequences; migration; clamping and unknown measures on load. Today's `LimitAlertsTests` cases move over unchanged in meaning.

### When it runs, and its cost
- Rules are checked only when a new reading arrives (`AppHost.Changed` → `CheckAlerts`, on the UI thread), as today: at most once per app per refresh interval (1 min by default), plus Codex readings found in its logs. `LimitsTimer` ticks every 20 s but only asks for a reading; it checks nothing itself. No timer per rule, no file read, no network.
- "For 5 min" is decided at the reading that completes it, not between readings.
- Per reading: each measure is computed once per window (`LimitPacing.Compute` already runs once per reading today) and shared by every rule; conditions look back only as far as they need (`for` M minutes: the last M min of readings; `fullIn`: the last 30 min), found from the end of the sorted list, never a scan of the 8 days. At most 20 rules × 8 conditions; groups are evaluated with short-circuit (an OR stops at its first true item, an AND at its first false one), but every condition with `for` M minutes is still updated each reading so its count stays right.
- In memory: the last 8 days of readings per app (`LimitHistory.Keep`), at most about 11,500 at one a minute; measured on the author's machine 2026-12-05: about 2,000 for Codex and 500 for Claude Code over 5 days. Expected cost: well under 1 ms per reading.
- `--perf` gets a line for the alert check (time per reading with the default rules and with 20 rules), measured before and after phase 2.

### UI (mockup: `alert-rules.png`)
- Built (phase 3): as below, except the marks are a filled dot and a ring (no check-circle icon yet) and the page uses the existing `alert_on` bell, so no new icon was needed.
- **Settings › Alerts**, a page of its own (the Tray page keeps only the tray switches). Two cards:
  - **Alerts**: the text about this computer only, the Send alerts switch, Pause for 1 hour (Resume while paused). With Send alerts off, the Rules card is greyed out (`TraySettings.Dim`).
  - **Rules**: one row per rule: a switch, its name in Emphasis, the conditions as a sentence under it, the note in muted, a scope tag (All apps / the app), a "default" tag for the built-in ids, Edit and Delete icon buttons (tips). Footer: "N rules · M on · 20 at most", Restore the default rules…; Add rule in the header (accent).
- **Rule dialog** (Add rule / Edit rule): Name, For, the conditions, Once per, Note, Sound. Conditions are drawn as a filter builder: each line starts with its joiner (the first "When", the next ones "AND" or "OR" as a small drop-down; changing it on any line changes the whole group, so a group never mixes them), then window, measure, above/below, value and unit, "for M min", and × (removes). A group is a tinted, indented box with its own joiner and its own "Add condition" / "Add group" (the inner level has no "Add group"); "Add condition" and "Add group" under the rule's group; a line's menu has "Move into a group". The sentence under the editor reads the tree back with brackets: "Weekly over 90 %, or (5-hour …, and Weekly …), or …". Below, **the alert with this reading**: the same tree with each condition's value now and ✓ / ✗, and ✓ / ✗ for each group, the title and text it would send, and one line saying whether it would send now. "Send a test" sends it with "(test)" in the title and adds no key. Save is off while a value is out of range.
- **Alert me…** on an app's Plan & limits card header (bell icon, ghost button): opens the dialog with that app and its shortest window.
- Tokens, `W.Section`, `W.Segmented` and the dialog follow `design-system.md`; new icon `bell` in `icons.json` (Fluent style).

## Phases
1. **Done 2026-12-05. Rules in Core.** `AlertRule`, `AlertNode` (groups and conditions), `IAlertMeasure` (`used`, `overPace`, `fullBeforeReset`, `forecastAtReset`, `elapsed`, `untilReset`, `fullAtShortPace`), the reset event, active hours (global and per rule), `AlertRules.Check`, `alertRules` in `default/settings.json`, migration, `AppHost.Alerts` switched over. The Alerts card shows the default rules with their switches and the active hours. The defaults change as in Default rules (1: the long-window guard; 2: 6 h; 3: the two branches; no sign-in rule).
2. **Done 2026-12-05. `for` minutes, `fullIn`** (the rate over the last 30 min of readings, in `AlertMeasures`, no `LimitRate` class), `once: again`. Note and sound already reach the Windows toast.
3. **Done 2026-12-05. Settings › Alerts page and the rule dialog**, with the preview and Send a test; Add, Edit, Delete, Restore; name, note and sound in the toast XML (`Notifier.Windows.Xml`) and `AlertPopup`.
4. **Done 2026-12-19. Alert me…** on the Plan & limits card (`LimitsView.AlertMe`, `AlertRuleCheck.ForApp`); `signIn` event (`SignInAlerts`).
5. **Done 2026-12-26: per account** (an account added is one more app under For, and its limits card has "Alert me…"). Left: Copilot's monthly window as a known length.

## To decide
- The burst rule: both conditions at once (proposed, as drawn), or either one? And "never notify again": once per weekly window (proposed), or once ever until the user turns the rule back on?
- "20 % over the pace line": 20 points (74 % when the line is at 54 %, proposed default) or 20 % of the line (65 % when it is at 54 %)? The dialog offers both.
- App rules: replace the All-apps rule they were copied from (proposed), or both fire?
- Groups: 3 levels and 8 conditions per rule (proposed), and one operator per group (no `A or B and C` without brackets)?
- Rule 1 now ignores the short window's own pace: a 5-hour window at 95 % in its last minutes alerts if the week is tight. Keep the old "over its own pace" too (AND), or not (proposed: not, as asked)?
- Rule 3 (b) counts "never full before the reset" as below 2 h, so it alerts then too (proposed); or only when it is full in the last 2 h?
- Alerts beyond limits (updates, Health, `ScanDiff` changes): proposed not in this plan, since scans run only while the window shows.
