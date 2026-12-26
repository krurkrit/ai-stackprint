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
            ("how.files", "how.claude.files"),
            ("how.agentsMd", "how.claude.agentsMd"),
            ("how.atStart", "how.claude.atStart"),
            ("how.below", "how.claude.below"),
            ("how.imports", "how.claude.imports"),
            ("how.rules", "how.claude.rules"),
            ("how.size", "how.claude.size"),
        ],
        ["codex"] =
        [
            ("how.perFolder", "how.codex.perFolder"),
            ("how.atStart", "how.codex.atStart"),
            ("how.below", "how.codex.below"),
            ("how.priority", "how.codex.priority"),
            ("how.limit", "how.codex.limit"),
            ("how.global", "how.codex.global"),
        ],
        ["gemini"] =
        [
            ("how.files", "how.gemini.files"),
            ("how.atStart", "how.gemini.atStart"),
            ("how.below", "how.gemini.below"),
            ("how.imports", "how.gemini.imports"),
        ],
        ["copilot"] =
        [
            ("how.files", "how.copilot.files"),
            ("how.rules", "how.copilot.rules"),
        ],
        ["cursor"] =
        [
            ("how.files", "how.cursor.files"),
            ("how.when", "how.cursor.when"),
            ("how.size", "how.cursor.size"),
        ],
        ["windsurf"] =
        [
            ("how.files", "how.windsurf.files"),
            ("how.folders", "how.windsurf.folders"),
        ],
        ["kiro"] =
        [
            ("how.files", "how.kiro.files"),
        ],
        ["qwen"] =
        [
            ("how.files", "how.qwen.files"),
            ("how.atStart", "how.qwen.atStart"),
            ("how.rules", "how.qwen.rules"),
            ("how.below", "how.qwen.below"),
        ],
        ["opencode"] =
        [
            ("how.files", "how.opencode.files"),
            ("how.atStart", "how.opencode.atStart"),
            ("how.below", "how.opencode.below"),
            ("how.more", "how.opencode.more"),
        ],
    };

    /// <summary>The ids of the lines (topic and text) for the rule <paramref name="ruleId"/> (<see cref="IContextRule.Id"/>), empty for one with none.</summary>
    public static IReadOnlyList<(string Topic, string Text)> For(string? ruleId) => ruleId != null && _how.TryGetValue(ruleId, out var lines) ? lines : [];
}
