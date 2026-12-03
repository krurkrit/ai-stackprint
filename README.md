# AI Stackprint
[![Coverage workflow](https://github.com/krurkrit/ai-stackprint/actions/workflows/coverage.yml/badge.svg)](https://github.com/krurkrit/ai-stackprint/actions/workflows/coverage.yml)
[![Codecov](https://codecov.io/gh/krurkrit/ai-stackprint/graph/badge.svg)](https://codecov.io/gh/krurkrit/ai-stackprint)
[![Coveralls](https://coveralls.io/repos/github/krurkrit/ai-stackprint/badge.svg?branch=main)](https://coveralls.io/github/krurkrit/ai-stackprint?branch=main)
[![Codacy Grade](https://app.codacy.com/project/badge/Grade/0ffdae29f57f4d53ac2de1699a68003e)](https://app.codacy.com/gh/krurkrit/ai-stackprint/dashboard?utm_source=gh&utm_medium=referral&utm_content=&utm_campaign=Badge_grade)
[![Codacy Coverage](https://app.codacy.com/project/badge/Coverage/0ffdae29f57f4d53ac2de1699a68003e)](https://app.codacy.com/gh/krurkrit/ai-stackprint/dashboard?utm_source=gh&utm_medium=referral&utm_content=&utm_campaign=Badge_coverage)

See every AI tool on your computer in one place: the apps, their plugins, skills, commands, agents, MCP servers, hooks, permissions, config files and logs, by level (System, Local, Project, User). Track token usage, cost and live usage limits. A desktop app for Windows, macOS and Linux; free and open source (MIT).

![The Usage page: tokens and cost by day, when you work, and where it went](docs/images/usage.png)

## What it does
- **Inventory.** Finds 45 AI tools and what they have installed: coding agents (Claude Code, Codex CLI, Gemini CLI, GitHub Copilot, Cline, OpenCode …), editors (Cursor, Windsurf, Zed, Kiro …), orchestrators, chat apps and local model runtimes. Lists plugins, skills, commands, agents, MCP and LSP servers, hooks and permission rules, each with its level and project.
- **Usage.** Tokens and estimated cost per day, model and project, read from the tools' own session logs. Keeps daily counts after a tool deletes its old logs (usage archive), and the highest limit percent per day for tools that keep no token counts.
- **Live limits (opt-in).** The plan's 5-hour and weekly limits for Claude Code, Codex CLI, Cursor, Gemini CLI and GitHub Copilot, with the pace to the next reset, a tray icon, a small widget that can stay on top, and alerts.
- **Health.** Warnings and guidelines for skills, plugins and project instruction files, and how much of the context window each project's files use.
- **Logs.** Every session and log file, searchable, with a viewer that follows the newest file.
- **Models.** Prices and context sizes of the main models, comparisons, and price against benchmark score.
- **Manage.** Add or remove skills, install or remove plugins with the tool's own CLI, edit config files: always after a confirm dialog, with a backup first.

<p>
  <img src="docs/images/logs-dark.png" alt="The Logs page: every session of Claude Code, by weekday" width="49%">
  <img src="docs/images/models-value-dark.png" alt="Models: price against benchmark score" width="49%">
</p>

## Privacy
- **Read-only by default.** Scanning only reads files; nothing on disk changes unless you confirm it in a dialog.
- **Nothing about you is sent anywhere.** Every network feature is off until you turn it on, and each one calls only its own host: live limits (each provider's own API, with the sign-in the tool already saved, read-only), the update check (GitHub), update checks for your tools and plugins (only the package hosts you allow, asking about package names only), model data (this repository) and benchmark scores (Artificial Analysis, with your own key). Tokens and keys are never shown, logged or exported.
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
- Text viewer/editor: [AvaloniaEdit](https://github.com/AvaloniaUI/AvaloniaEdit) and [TextMateSharp](https://github.com/danipen/TextMateSharp) (MIT)
- UI icons: [Fluent UI System Icons](https://github.com/microsoft/fluentui-system-icons) (MIT)
- App logos: [LobeHub Icons](https://github.com/lobehub/lobe-icons) (MIT) and [Simple Icons](https://github.com/simple-icons/simple-icons) (CC0). Logos are trademarks of their owners and identify the apps only.
- Model prices: [LiteLLM](https://github.com/BerriAI/litellm) model data (MIT). Benchmark scores: [Artificial Analysis](https://artificialanalysis.ai/) (with your own API key).
