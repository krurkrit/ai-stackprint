// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Text.Json;

namespace AiStackprint.Services;

/// <summary>
/// Lines changed in a Claude Code session: each Edit, MultiEdit or Write that succeeded leaves a <c>toolUseResult</c> object with a
/// <c>structuredPatch</c>; a new file (<c>type: "create"</c>) has an empty patch, so its <c>content</c> counts as added. A rejected or failed
/// edit leaves a text result instead and is not counted. A result written twice (same tool call) counts once.
/// </summary>
internal partial class ClaudeSessionParser
{
    public IEnumerable<LineEdit> Edits(IEnumerable<ReadOnlyMemory<byte>> lines)
    {
        var seen = new HashSet<string>();
        foreach (var e in LogParsers.Json(lines, "\"structuredPatch\""))   // only edit results; the rest of the log is not parsed
        {
            if (!e.TryGetProperty("toolUseResult", out var r) || r.ValueKind != JsonValueKind.Object || e.Time() is not { } time
                || r.Str("filePath") is not { Length: > 0 } file || !r.TryGetProperty("structuredPatch", out var patch))
            {
                continue;
            }

            if (ToolUseId(e) is { Length: > 0 } id && !seen.Add(id))
            {
                continue;
            }

            var (added, removed) = r.Str("type") == "create" && patch.GetArrayLength() == 0
                ? (LineCount.Lines(r.Str("content")), 0)
                : LineCount.Patch(patch);
            if (added + removed > 0)
            {
                yield return new(DateOnly.FromDateTime(time), LogParsers.ProjectName(e.Str("cwd")), file, added, removed);
            }
        }
    }

    /// <summary>The tool call this result answers: the first tool_result's <c>tool_use_id</c> in the message.</summary>
    private static string? ToolUseId(JsonElement e)
    {
        var content = e.Get("message").Get("content");
        if (content.ValueKind != JsonValueKind.Array)
        {
            return null;
        }

        foreach (var c in content.EnumerateArray())
        {
            if (c.Str("tool_use_id") is { Length: > 0 } id)
            {
                return id;
            }
        }
        return null;
    }
}
