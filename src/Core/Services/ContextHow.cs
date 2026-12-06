// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>
/// How an app reads its instruction files, in a few short lines for the project page's Instructions tab (beside the files): which files, from which
/// folders, in what order, which one wins and the limit. Only what the app's documentation says (see <c>docs/architecture.md</c>, Context per project);
/// a topic it does not document is left out, never guessed.
/// </summary>
public static class ContextHow
{
    private static readonly Dictionary<string, (string Topic, string Text)[]> _how = new(StringComparer.Ordinal)
    {
        ["claude"] =
        [
            ("Files", "CLAUDE.md, .claude/CLAUDE.md and CLAUDE.local.md; your ~/.claude/CLAUDE.md and rules; the managed policy"),
            ("Folders", "the start folder and every folder above it; CLAUDE.md in folders below loads when Claude Code reads files there"),
            ("Imports", "@path lines load that file too, up to four hops"),
            ("Rules", ".claude/rules files with paths: load only for matching files"),
            ("Limit", "a warning past 40,000 characters; nothing is cut"),
        ],
        ["codex"] =
        [
            ("Per folder", "one file: AGENTS.override.md, else AGENTS.md, else a project_doc_fallback_filenames name"),
            ("Folders", "from the project root (.git, or project_root_markers) down to the start folder"),
            ("Priority", "files are joined in that order: the one closer to the start folder comes later and wins a conflict"),
            ("Limit", "the files together stop at project_doc_max_bytes (32 KiB by default, config.toml), without a warning"),
            ("Global", "~/.codex/AGENTS.override.md or AGENTS.md comes first; whether it counts toward the limit is not documented"),
        ],
        ["gemini"] =
        [
            ("Files", "GEMINI.md, or the names in context.fileName"),
            ("Imports", "@path lines load that file too"),
            ("Folders", "files in folders below load when Gemini CLI works there"),
        ],
        ["copilot"] =
        [
            ("Files", ".github/copilot-instructions.md and the nearest AGENTS.md"),
            ("Rules", ".instructions.md files load for the files their applyTo matches"),
        ],
        ["cursor"] =
        [
            ("Files", ".mdc files in .cursor/rules; plain .md files there are ignored"),
            ("When", "alwaysApply loads always, globs for matching files, a description lets the agent decide"),
            ("Size", "a guideline of 500 lines per rule"),
        ],
        ["windsurf"] =
        [
            ("Files", "global_rules.md; .devin/rules and .windsurf/rules by their trigger; AGENTS.md, AGENTS.local.md and AGENT.md"),
            ("Folders", "AGENTS.md files down to the start folder"),
        ],
        ["kiro"] =
        [
            ("Files", "~/.kiro/steering and .kiro/steering by their inclusion; AGENTS.md"),
        ],
        ["qwen"] =
        [
            ("Files", "QWEN.md, or the names in context.fileName; .qwen/QWEN.local.md; AGENTS.md"),
            ("Folders", "from ~/.qwen down to the start folder"),
        ],
        ["opencode"] =
        [
            ("Files", "~/.config/opencode/AGENTS.md, else ~/.claude/CLAUDE.md; the first AGENTS.md going up, else CLAUDE.md"),
            ("More", "the instructions paths and globs in opencode.json; web addresses are not read here"),
        ],
    };

    /// <summary>The lines for the rule <paramref name="ruleId"/> (<see cref="IContextRule.Id"/>), empty for one with none.</summary>
    public static IReadOnlyList<(string Topic, string Text)> For(string? ruleId) => ruleId != null && _how.TryGetValue(ruleId, out var lines) ? lines : [];
}
