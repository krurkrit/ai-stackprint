# Typography

How text is chosen, sized and weighted. The size and weight tables are also in `design-system.md`; this page says which helper to call and what the user can change. Code: `src/App/Ui/Widgets.cs` (`Txt`, `Sel`, `Title`, `Mono`, `H1`, `Size`), `Theme.cs` (font stacks, scale, weights), `Tokens.cs` (`TextSize`).

## Rules

1. Never write a font size, family or weight in a view. Pass a `TextSize.*` token to a `W` helper; `DesignTokenTests` fails on a literal size.
2. Sizes are written for a 14 px base. `W.Size(px)` multiplies by `W.Scale` (Settings › Appearance › size, 12 to 18 px, divided by 14), so everything scales together.
3. Weights are never fixed: `W.Body` (default 400) for text, `W.Emphasis` (500) for emphasis, `W.Heading` (SemiBold, or Bold when Emphasis is SemiBold or more, or the user's heading weight) for titles. The user sets them in Appearance (300 to 700 each; the side menu has its own setting).
4. Fonts are not bundled or downloaded. Stack: the chosen family (default Inter), then Noto Sans, then the platform default (`Theme.Font`); a language Inter has no letters for puts its own font before the default one (`LanguageFonts`). Code, logs, paths and config values use `Theme.Mono` (default JetBrains Mono, then Cascadia Mono, Consolas, Menlo, monospace) at `Theme.MonoSize` (10 to 18, default 12.5 at the base size).
5. Text colour is a resource key through `W.Themed` (`Text`, `Muted`, `WarningKey`, `ErrorKey`, `Accent` …). No hex in views.

## Which helper

| Need | Call | Weight | Notes |
|---|---|---|---|
| Normal text | `Txt(s, TextSize.Body)` | Body | wraps by default |
| Emphasis, a name in a row or table | `Txt(s, size, true)` | Emphasis | the `bold` flag means Emphasis, not Bold |
| Secondary or hint text | `Txt(s, TextSize.Description, false, Muted)` | Body | muted colour key |
| Card title, header name | `Title(s, TextSize.Subtitle or Title)` | Heading | the Headings font setting; `Subtitle` is its size, `Title` a quarter larger |
| Big figure on a card | `Figure(s)` | Numbers | `TextSize.Display`, the Numbers font setting |
| Page title | `H1(s)` or `H1(parent, go, name)` (`PageTitle(s)`) | Page title | `TextSize.Page`, the Page title font setting; parent part is muted and clickable |
| Selectable text (copy by drag) | `Sel(s, size, bold)` | Body or Heading | not inside a click target |
| Path, command, code value | `Mono(s)` (`TextSize.Path`); other controls set `W.PathFont` | Path | `W.PathFont` |
| Name with a muted line under it | `Table.NameDesc(name, desc)` | Body/Emphasis + Caption | description is one line, ellipsis |
| Code viewer or editor | `CodeView` | n/a | `Theme.Mono`, `Theme.MonoSize` |

Numbers made only of digits and separators (up to 24 characters) automatically get tabular figures (`tnum`) so columns of numbers line up; do not set it yourself.

## Size ladder (14 px base)

`ChartLabel` 10 (axis ticks, graph times) · `MenuSection` 10 · `Description` 12 (hints, legends, the line under a name) · `TableCell` 12 · `TableHeader` 12 · `Badge` 12 (chips, status pills, counts) · `Path` 12 (code font) · `Body` 14 · `Subtitle` 16 (card titles) · `Title` 20 · `Page` 24 · `Display` 32. Pick the nearest step; add a new step only with a comment in `Tokens.cs` and a row in `design-system.md`.

## Where text appears

| Place | Size and weight |
|---|---|
| Page title | `Page`, Heading |
| Card title (`W.Section`) | `Subtitle`, Heading |
| Section title inside a page | `Title` or `Subtitle` (`Title(...)`), Heading |
| Table header | `TableHeader` (its own weight), Muted, one line with ellipsis, tooltip with the full header only when cut off |
| Table main value | `Body`, Emphasis; other cells `TableCell` |
| Side menu item | `Body`, `menuWeight`; section label `MenuSection`, Muted |
| Big number on a tile | `Display`, Heading |
| Chips, badges | `Badge` (the `bold` flag does not change its weight) |
| Logs, paths, configs | Mono at `Theme.MonoSize` |

## Overflow

Table headers and one-line descriptions use `TextWrapping.NoWrap` with `TextTrimming.CharacterEllipsis` and a tooltip. Star columns clip their cells (`ClipToBounds`). Inputs size themselves from the font (`Theme.Inputs`, `Theme.InputHeight`); do not set a height on a text box or button.

## Settings that change type (`default/settings.json`)

One setting, `fonts` (`Settings.Fonts`), holds every font setting by key: one per role in `FontRoles`, named for where it is used: `body`, `name`, `description`, `pageTitle`, `cardTitle`, `figure`, `tableHeader`, `tableCell`, `badge`, `chartLabel`, `menuItem`, `menuSection`, `code`, `path` (the keys of earlier versions, `emphasis`, `heading`, `page`, `numbers`, `notes`, `fine`, `menu` and `log`, are renamed on load by `FontRoleMigration`). Each has an optional `parent` and three fields, `family`, `size`, `weight`. A field with no `mode` is its own `value` (`set`) when there is no parent and the parent's value (`link`) when there is one; `adjust` (the parent's plus `value`, size and weight only) is always written. Defaults: Name adjusts Body's weight by +200 (600), Card title adjusts Name by +2 px and +100 (16 px, 700), Page title and Figure adjust Card title by +8 px, Description is Body −2, Table header and Badge are Description with +200, Table cell is Description, Chart label is Body −4, Menu item adjusts Body by +100 (500), Menu section is Chart label, Path is Code −2, Log and code is its own.

- **Which role follows which** (defaults at a 14 px Body, and what a different Body does): ![Font hierarchy](images/font-hierarchy.svg) Redraw it when a default in `default/settings.json` `fonts` changes.
- **Rules** (`Core/Services/FontRuleSet`): `Resolve(key)` gives family, size and weight, each fitted to that setting's own limits (size: clamp, then snap to the step that starts at min; weight: the nearest allowed value, a tie goes the way of the offset). Limits are the app's (`FontRoles`: Body, Name and Menu item 12–18 px, Card title 12–28, Page title 16–48, Figure 16–64, Description, Table header, Table cell and Badge 8–16, Chart label and Menu section 8–14, Log and code 10–18, Path 8–18 px, weights 300–700 in steps of 100); a setting may override them with `limit` (`min`/`max`/`step` or `options`). Weights must be 1–1000. `WouldCycle`, `SetParent`, `SetMode`, `SetNumber` keep a look when the mode or parent changes; `Validate` names a loop, an unknown parent, a link without a parent or a bad value. A file that fails `Validate` loads with the default fonts (the file stays until a save).
- **Control** (`Ui/FontSetting`, `.Fields`): one row for any key, always all four inputs: parent drop-down with a chain icon, then family, size and weight, each behind a mode button (`↳` use the parent's, `±` adjust, `✎` set; disabled while there is no parent). The label is the page's. Loops are not offered in the parent list. A page builds one per role, keeps the list, and refreshes the others when one changes (what links to it moved).
- **Applied** by `Theme.Appearance`: Body size scales every `TextSize`; the steps below Body are the sizes of their roles (`TextSize.Apply`: Card title = `Subtitle`, a quarter larger = `Title`, Page title = `Page`, Figure = `Display`, and one step per role of the same name: `Description`, `TableCell`, `TableHeader`, `Badge`, `ChartLabel`, `MenuSection`, `Path`; `Small`, `Caption` and `Tiny` are old names for Table cell, Description and Chart label until each place in the views names its own role); Page title and Numbers also apply their weight and family (`W.PageWeight`, `PageFont`, `NumbersWeight`, `NumbersFont`); every other step applies its own to the text of its size: a step is a `TextStep` (a size and the role it belongs to), so `Txt`, `Sel`, `WithDot`, `Face` (text drawn by hand) and `Styled` (a button or check box) add the role's family and weight without a change at the call (`W.RoleFonts`, by role key); Name and Menu item apply their family and weight, and their size as a scale over Body's (`W.EmphasisScale`, `MenuScale`: 1 while they follow Body); Log and code go to `Theme.Mono`; the Appearance page (`AppearanceSection`) shows the controls and a preview.
- **Saved** as `fonts` in `settings.json`: only what differs from the default, and nothing the parent already implies (`FontRuleSet.Compact`: no empty parent, no empty field, no mode that is the default one). A mode stays when the built-in default has another one, and an empty `parent` stays when the default has a parent, so a default can be turned off. Earlier 0.x builds had one flat key per value (`fontFamily`, `fontSize`, `bodyWeight`, …): they are dropped when loading, not converted (0.x formats may change freely; from 1.0 they need versions and upgrade steps, see AGENTS.md).

## Wording in text

Page and nav names: Dashboard, Apps, Plugins, Skills, Commands, Agents, Servers, Hooks, Usage, Models, Logs, Health, Settings. Pair order is "Plugins and skills" (never "Skills and plugins"). See `conventions.md`.
