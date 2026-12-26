# AI Stackprint
[![Coverage workflow](https://github.com/krurkrit/ai-stackprint/actions/workflows/coverage.yml/badge.svg)](https://github.com/krurkrit/ai-stackprint/actions/workflows/coverage.yml)
[![Codecov](https://codecov.io/gh/krurkrit/ai-stackprint/graph/badge.svg)](https://codecov.io/gh/krurkrit/ai-stackprint)
[![Coveralls](https://coveralls.io/repos/github/krurkrit/ai-stackprint/badge.svg?branch=main)](https://coveralls.io/github/krurkrit/ai-stackprint?branch=main)
[![Codacy Grade](https://app.codacy.com/project/badge/Grade/0ffdae29f57f4d53ac2de1699a68003e)](https://app.codacy.com/gh/krurkrit/ai-stackprint/dashboard?utm_source=gh&utm_medium=referral&utm_content=&utm_campaign=Badge_grade)
[![Codacy Coverage](https://app.codacy.com/project/badge/Coverage/0ffdae29f57f4d53ac2de1699a68003e)](https://app.codacy.com/gh/krurkrit/ai-stackprint/dashboard?utm_source=gh&utm_medium=referral&utm_content=&utm_campaign=Badge_coverage)

See every AI tool on your computer in one place: the apps, their plugins, skills, commands, agents, MCP servers, hooks, permissions, config files and logs, by level (System, Local, Project, User). Track token usage, cost and live usage limits. A desktop app for Windows, macOS and Linux; free and open source (MIT).

![Dashboard: what each app has installed, by kind and level, with usage and live limits](docs/images/dashboard.png)

## Features
| Feature | What you get |
|---|---|
| **[Dashboard](#dashboard)** | Every app, plugin, skill, command, agent and server in one picture, with today's usage and live limits. |
| **[Apps](#apps)** | 45 AI tools recognized: coding agents (Claude Code, Codex CLI, Gemini CLI, GitHub Copilot, Cline, OpenCode …), editors (Cursor, Windsurf, Zed, Kiro …), orchestrators, chat apps and local model runtimes. |
| **Plugins, skills, commands, agents, servers, hooks** | A searchable list of each, with its app, level and project. Add or remove skills, install or remove plugins with the tool's own CLI. |
| **Agents sync** | Compare instruction files and skills between apps and copy a change across. |
| **Permissions** | What each app may do, and how it signs in. |
| **[Usage](#usage)** | Tokens and estimated cost by day, app, model and project, and lines changed. Daily counts are kept after a tool deletes its old logs. |
| **[Live limits](#weekly-limit) (opt-in)** | The 5-hour and weekly limits of Claude Code, Codex CLI, Cursor, Gemini CLI and GitHub Copilot, with your pace and a forecast to the reset, a tray icon, a small widget and alerts. |
| **[Models](#models)** | Prices and context sizes, a side-by-side comparison, and benchmark score against cost per task. |
| **[Logs](#logs)** | Every session and log file, searchable, with a viewer that follows the newest file. |
| **Health** | Warnings and guidelines for skills, plugins and instruction files, and how much of the context window each project's files use. |

Changes to your files always need a confirm dialog, and a backup is made first.

### Dashboard
The picture at the top of this page: how many plugins, skills, commands, agents and servers each app has, and at which level.

### Apps
The tools found on this computer and what each one has installed.

![Apps: the list of AI tools with their status and counts](docs/images/apps.png)

### Usage
Read from the tools' own session logs; nothing is uploaded.

![Usage: tokens by day for each app, totals, estimated cost and lines changed](docs/images/usage.png)

#### Weekly limit
Claude Code's weekly limit against an even pace, with a forecast to the reset.

![Usage, Claude Code: weekly and 5-hour limits with pace and forecast](docs/images/usage-claude-weekly-limit.png)

### Models
**Compare** puts up to four models side by side: sizes, prices and a radar chart.

![Models, Compare: three models side by side](docs/images/models-compare.png)

**Value** plots benchmark score against cost per task. The Pareto line joins the models that nothing as cheap beats. It needs your own free [Artificial Analysis](https://artificialanalysis.ai/) key.

![Models, Value: benchmark score against cost per task with the Pareto line](docs/images/models-value.png)

### Logs
Sessions by weekday, a summary of prompts, tool calls and tokens, and every file.

![Logs: Claude Code sessions by weekday, with a summary](docs/images/logs.png)

## Privacy
- **Read-only by default.** Scanning only reads files; nothing on disk changes unless you confirm it in a dialog.
- **Nothing about you is sent anywhere.** Every network feature is off until you turn it on, Settings › Network lists them all with what each one sends, and each one calls only its own host: live limits (each provider's own API, with the sign-in the tool already saved, read-only), the update check (GitHub), update checks for your tools and plugins (only the package hosts you allow, asking about package names only), model data (this repository) and benchmark scores (Artificial Analysis, with your own key). Tokens and keys are never shown, logged or exported.
- **Your data stays in `~/.ai-stackprint`**, and you can export or import it from Settings.

## Install
Download the installer for Windows, macOS or Linux from [Releases](https://github.com/krurkrit/ai-stackprint/releases). On a Mac, see [docs/install-macos.md](docs/install-macos.md): the installer is not notarized yet, so Gatekeeper needs one extra step.

To run from source (needs the .NET 10 SDK):

```
dotnet run --project src/App
```

The UI font is [Inter](https://rsms.me/inter/) when installed (then Noto Sans, then the system font); fonts are never bundled or downloaded.

## Contributing
Built with Avalonia 12 and .NET 10, in C# only. Read [AGENTS.md](AGENTS.md) for the rules and [docs/README.md](docs/README.md) for where things are; adding a tool is usually one entry in `default/apps.json` ([docs/adding-apps.md](docs/adding-apps.md)).

## Third-party assets
- Installer and update packages: [Velopack](https://github.com/velopack/velopack) (MIT)
- Markdown previews: [Markdig](https://github.com/xoofx/markdig) (BSD-2-Clause); SVG images in them: [Svg.Skia](https://github.com/wieslawsoltes/Svg.Skia) (MIT), [SVG.NET](https://github.com/svg-net/SVG) (MS-PL), [ExCSS](https://github.com/TylerBrinks/ExCSS) (MIT)
- Text viewer/editor: [AvaloniaEdit](https://github.com/AvaloniaUI/AvaloniaEdit) and [TextMateSharp](https://github.com/danipen/TextMateSharp) (MIT)
- UI icons: [Fluent UI System Icons](https://github.com/microsoft/fluentui-system-icons) (MIT)
- App logos: [LobeHub Icons](https://github.com/lobehub/lobe-icons) (MIT) and [Simple Icons](https://github.com/simple-icons/simple-icons) (CC0). Logos are trademarks of their owners and identify the apps only.
- Model prices: [LiteLLM](https://github.com/BerriAI/litellm) model data (MIT). Benchmark scores: [Artificial Analysis](https://artificialanalysis.ai/) (with your own API key).
