---
name: ux-audit
description: Audit the app's screens for UX problems against the agreed decisions and design system; argument picks the scope (a page name, `diff`, or nothing for every page).
disable-model-invocation: true
---

# UX audit

Look at the real screens, judge each against the project's agreed rules and the lenses below, and report findings. The audit only reports: change code only when the user asks after reading the report.

## Steps

1. **Scope.** From the argument:
   - a page name (`Dashboard`, `Limits`, `Library`, …): that page;
   - `diff`: the pages whose UI files changed (`git status --short src/App/Ui`; map files to pages with `docs/feature-map.md`);
   - nothing: every page.

   Done when you have a list of pages.

2. **Capture.** Run `pwsh build/test-and-capture.ps1 -Out <scratchpad>/ux-audit -Filter "FullyQualifiedName~ScreenshotTests"` (headless, light and dark; about a minute). If a screenshot test fails, report the failure and audit the pictures that exist. Done when the PNGs for every page in scope are on disk.

3. **Rules.** For each page in scope, read only its sections (search headings, never read a doc whole):
   - `docs/decisions.md`: the page's heading and any feature on it;
   - `docs/conventions.md`: lists, cards, labels, page names;
   - `docs/typography.md` and `docs/design-system.md` (`## Components`, `## Page header and text`, `## Dialogs and pop-ups`) when a lens below needs them.

   Done when every page has its agreed decisions in hand.

4. **Look.** Open every in-scope PNG, light and dark, with Read. Apply every lens to every picture. For `diff` scope also read the changed UI code for what pictures cannot show (states, `Busy`, literals). Done when each picture has at least one line in your notes: a finding or "clean".

5. **Report** (format below). Done when every in-scope page appears in the report.

## Lenses

- **Decision drift**: the screen differs from what `decisions.md` or `conventions.md` agreed (order, wording, column set, placement). Cite the section.
- **Hierarchy**: the one thing the page is for is not the first thing the eye lands on; competing emphasis; headings that do not lead.
- **Consistency**: the same thing looks, is named or is ordered differently on two pages (levels not in System, Local, Project, User order; a card not built with `W.Section`; a different word for the same action).
- **States**: empty, loading (`Busy` at once, spinner on refresh with last data kept), error (message plus Retry), first run, off-by-default features. A state with no screenshot goes under "Not seen".
- **Legibility**: contrast in dark and light, text cut off or wrapping badly, numbers not aligned, colors carrying meaning with no text or icon beside them.
- **Rhythm**: spacing, alignment and sizes off the token ladder (`design-system.md` › Tokens); uneven gaps between like elements.
- **Affordance**: clickable things that do not look clickable, or the reverse; destructive actions without a confirm; unclear what a toggle changes.
- **Wording**: jargon, internal names leaking (ids, enum names), inconsistent capitalization, labels that describe the code rather than the user's task.
- **Trust**: anything that could make the user doubt the privacy rules (network or write actions that do not say what they send or change, per `AGENTS.md` › Rules).

## Report

Lead with a one-line count (pages audited, findings by severity). Then one table, most severe first:

| Severity | Page | Lens | Finding | Rule or reason | Fix |
|---|---|---|---|---|---|

- Severity: **blocker** (wrong or misleading information, a broken agreed decision, a privacy-trust gap), **major** (slows or confuses a common task), **minor** (polish).
- Page cell names the screenshot file's full absolute path.
- Rule cell cites the doc section (`decisions.md` › Limits) or names the heuristic.

Close with **Not seen**: states and interactions the screenshots do not show (hover, dialogs, narrow windows, real data volumes), so the user knows what still needs a look in the running app (`dotnet run --project src/App`).
