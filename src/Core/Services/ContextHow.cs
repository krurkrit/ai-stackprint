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
            ("AGENTS.md", "read when there is no CLAUDE.md in the start folder or above; the Project instructions setting in /config reads both"),
            ("At start", "the start folder and every folder above it"),
            ("Below", "a folder's file loads when Claude Code first reads or edits a file there"),
            ("Imports", "@path lines load that file too, up to four hops"),
            ("Rules", ".claude/rules files with paths: load only for matching files"),
            ("Size", "keep each file under about 200 lines"),
        ],
        ["codex"] =
        [
            ("Per folder", "one file: AGENTS.override.md, else AGENTS.md, else a project_doc_fallback_filenames name"),
            ("At start", "built once per session, from the project root (.git, or project_root_markers) down to the start folder"),
            ("Below", "folders below the start folder are not part of the session; start Codex there to load them"),
            ("Priority", "files are joined in that order: the one closer to the start folder comes later and wins a conflict"),
            ("Limit", "Codex stops adding files at project_doc_max_bytes together (32 KiB by default, config.toml)"),
            ("Global", "~/.codex/AGENTS.override.md or AGENTS.md comes first; whether it counts toward the limit is not documented"),
        ],
        ["gemini"] =
        [
            ("Files", "GEMINI.md, or the names in context.fileName; AGENTS.md only if listed there"),
            ("At start", "~/.gemini/GEMINI.md, then the start folder and its parents up to the .git folder"),
            ("Below", "folders below are scanned (.gitignore and .geminiignore apply); when they load is not documented"),
            ("Imports", "@path lines load that file too"),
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
            ("Files", "QWEN.md, .qwen/QWEN.local.md and AGENTS.md"),
            ("At start", "~/.qwen/QWEN.md, the project's files and ~/.qwen/rules; .qwen/rules in a trusted folder"),
            ("Rules", "a rule with paths: loads when a matching file is read or edited"),
            ("Below", "when QWEN.md in folders below loads is not documented"),
        ],
        ["opencode"] =
        [
            ("Files", "AGENTS.md; CLAUDE.md in a folder without one; global ~/.config/opencode/AGENTS.md, else ~/.claude/CLAUDE.md"),
            ("At start", "the global file, then each file from the start folder up toward home (outside home: to the project root)"),
            ("Below", "loaded when a file there is read or the folder is listed; later edits need a new session"),
            ("More", "the instructions paths, globs and web addresses in opencode.json (web addresses are not read here)"),
        ],
    };

    /// <summary>The lines for the rule <paramref name="ruleId"/> (<see cref="IContextRule.Id"/>), empty for one with none.</summary>
    public static IReadOnlyList<(string Topic, string Text)> For(string? ruleId) => ruleId != null && _how.TryGetValue(ruleId, out var lines) ? lines : [];
}
