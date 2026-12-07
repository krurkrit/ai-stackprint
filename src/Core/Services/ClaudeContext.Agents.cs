// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Text.Json;

using static AiStackprint.Services.ContextBudget;

namespace AiStackprint.Services;

/// <summary>
/// When Claude Code reads AGENTS.md (code.claude.com/docs/en/memory): by default only when no folder from the start folder up has a CLAUDE.md,
/// .claude/CLAUDE.md or CLAUDE.local.md (the user and managed files do not count), and then a sub-folder's AGENTS.md on demand if that folder has none
/// of the three. The instructionFiles setting reads both, or no AGENTS.md; sub-folders under "both" are not documented, so they are not listed.
/// </summary>
internal partial class ClaudeContext
{
    private static (List<string> AtStart, List<string> Below) Agents(string start, string claudeHome)
    {
        var userFile = Path.Combine(claudeHome, "CLAUDE.md");
        var mode = Mode(Path.Combine(claudeHome, "settings.json"));
        var both = mode == "claude-md-and-agents-md";
        var standIn = mode is null or "claude-md-or-agents-md" && !Ancestors(start).Any(d => OwnFiles(d).Any(f => File.Exists(f) && !Same(f, userFile)));
        if (!both && !standIn)
        {
            return ([], []);
        }

        List<string> atStart = [.. Ancestors(start).SelectMany(d => new[] { Path.Combine(d, "AGENTS.md"), Path.Combine(d, ".claude", "AGENTS.md") })];
        List<string> below = standIn ? [.. Below(start, ["AGENTS.md"]).Where(f => !OwnFiles(Path.GetDirectoryName(f)!).Any(File.Exists))] : [];
        return (atStart, below);
    }

    private static string[] OwnFiles(string dir) => [Path.Combine(dir, "CLAUDE.md"), Path.Combine(dir, ".claude", "CLAUDE.md"), Path.Combine(dir, "CLAUDE.local.md")];

    /// <summary>pluginConfigs[the built-in AGENTS.md plugin].options.instructionFiles in the user settings; null when not set.</summary>
    private static string? Mode(string settings)
    {
        if (!File.Exists(settings))
        {
            return null;
        }

        try
        {
            using var doc = JsonDocument.Parse(ReadText(settings), new JsonDocumentOptions { AllowTrailingCommas = true, CommentHandling = JsonCommentHandling.Skip });
            foreach (var id in new[] { "cc-plugin-agents-md@builtin", "agents-md@builtin" })
            {
                if (Child(Child(Child(Child(doc.RootElement, "pluginConfigs"), id), "options"), "instructionFiles") is { ValueKind: JsonValueKind.String } v)
                {
                    return v.GetString();
                }
            }
        }
        catch (JsonException) { return null; }

        return null;
    }

    private static JsonElement? Child(JsonElement? e, string name) => e is { ValueKind: JsonValueKind.Object } o && o.TryGetProperty(name, out var v) ? v : null;
}
