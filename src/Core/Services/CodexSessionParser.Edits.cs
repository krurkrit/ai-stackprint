// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Text.Json;

namespace AiStackprint.Services;

/// <summary>
/// Lines changed in a Codex session: each completed <c>FileChange</c> item (an <c>item_completed</c> event) lists its files: <c>add</c> counts the
/// new file's lines, <c>delete</c> the removed file's lines, <c>update</c> the <c>+</c>/<c>-</c> lines of its <c>unified_diff</c>. The patch
/// command itself is not counted, so a change counts once.
/// </summary>
internal partial class CodexSessionParser
{
    public IEnumerable<LineEdit> Edits(IEnumerable<ReadOnlyMemory<byte>> lines)
    {
        var project = "";
        var seen = new HashSet<string>();
        foreach (var e in LogParsers.Json(lines, "session_meta", "\"FileChange\""))
        {
            var p = e.Get("payload");
            if (e.Str("type") == "session_meta")
            {
                project = p.Str("cwd") is { Length: > 0 } cwd ? LogParsers.ProjectName(cwd) : project;
                continue;
            }

            var item = p.Get("item");
            if (p.Str("type") != "item_completed" || item.Str("type") != "FileChange" || item.Str("status") != "completed" || e.Time() is not { } time
                || (item.Str("id") is { Length: > 0 } id && !seen.Add(id)) || item.Get("changes") is not { ValueKind: JsonValueKind.Object } changes)
            {
                continue;
            }

            foreach (var c in changes.EnumerateObject())
            {
                var kind = c.Value.Get("type");
                var type = kind.ValueKind == JsonValueKind.String ? kind.GetString() : kind.Str("type");
                var (added, removed) = type switch
                {
                    "add" => (LineCount.Lines(c.Value.Str("content")), 0),
                    "delete" => (0, LineCount.Lines(c.Value.Str("content"))),
                    "update" => LineCount.Diff(c.Value.Str("unified_diff")),
                    _ => (0, 0)
                };
                if (added + removed > 0)
                {
                    yield return new(DateOnly.FromDateTime(time), project == "" ? "(unknown)" : project, c.Name, added, removed);
                }
            }
        }
    }
}
