// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Text.Json;

namespace AiStackprint.Services;

public static class LogParsers
{
    /// <summary>The number of the line the JSON reader is handing out (per thread: a parse runs on one thread); 0 outside a parse.</summary>
    [ThreadStatic]
    internal static long CurrentLine;

    private static readonly ILogParser[] _all = [new ClaudeSessionParser(), new CodexSessionParser(), new OpenCodeUsage()];
    public static ILogParser? Find(string? format) => format == null ? null : _all.FirstOrDefault(p => p.Format == format);

    /// <summary>The lines a parser has been given so far: a session read in pieces (<see cref="ISessionFeed"/>) numbers each piece's lines after the ones before.</summary>
    internal sealed class LineCounter
    {
        public long Count { get; set; }
    }

    /// <summary>
    /// Each line as JSON; lines that are not JSON (or cut off) are skipped, and so are lines without any of <paramref name="needs"/> (when given):
    /// a plain text search is far cheaper than parsing the large lines that cannot matter.
    /// Each element is valid only until the loop moves to the next line (its document is then returned to the pool): read what you need, keep no element.
    /// </summary>
    internal static IEnumerable<JsonElement> Json(IEnumerable<ReadOnlyMemory<byte>> lines, params string[] needs) => Json(lines, new LineCounter(), needs);

    /// <summary>Like the other overload, numbering the lines after the <see cref="LineCounter.Count"/> lines already counted (and counting these).</summary>
    internal static IEnumerable<JsonElement> Json(IEnumerable<ReadOnlyMemory<byte>> lines, LineCounter counter, params string[] needs)
    {
        var keys = needs.Select(System.Text.Encoding.UTF8.GetBytes).ToArray();
        foreach (var l in lines)
        {
            var n = ++counter.Count;
            if (l.Span.IndexOfAnyExcept(" \t\r"u8) < 0 || (keys.Length > 0 && !Any(l.Span, keys)))
            {
                continue;
            }

            JsonDocument d;
            try { d = JsonDocument.Parse(l); }
            catch (JsonException) { continue; }
            using (d)
            {
                CurrentLine = n;   // steps made while this line is handled get its number (new LogEntry reads it)
                yield return d.RootElement;
                CurrentLine = 0;
            }
        }
    }

    private static bool Any(ReadOnlySpan<byte> line, byte[][] keys)
    {
        foreach (var k in keys)
        {
            if (line.IndexOf(k) >= 0)
            {
                return true;
            }
        }

        return false;
    }

    internal static string Str(this JsonElement e, string k) => e.ValueKind == JsonValueKind.Object && e.TryGetProperty(k, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString()! : "";
    /// <summary>True when property <paramref name="k"/> is the string <paramref name="value"/>; compared in place, no string is made.</summary>
    internal static bool Is(this JsonElement e, string k, string value) => e.ValueKind == JsonValueKind.Object && e.TryGetProperty(k, out var v) && v.ValueKind == JsonValueKind.String && v.ValueEquals(value);
    internal static JsonElement Get(this JsonElement e, string k) => e.ValueKind == JsonValueKind.Object && e.TryGetProperty(k, out var v) ? v : default;
    internal static long Num(this JsonElement e, string k) => e.Get(k) is { ValueKind: JsonValueKind.Number } v && v.TryGetInt64(out var n) ? n : 0;
    internal static DateTime? Time(this JsonElement e) => DateTime.TryParse(e.Str("timestamp"), System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.RoundtripKind, out var t) ? t.ToLocalTime() : null;

    /// <summary>Text of a string or of a list of {type:text|input_text|output_text, text} blocks.</summary>
    internal static string Text(JsonElement content) => content.ValueKind switch
    {
        JsonValueKind.String => content.GetString()!,
        JsonValueKind.Array => string.Join("\n", content.EnumerateArray().Select(b => b.ValueKind == JsonValueKind.String ? b.GetString()! : b.Str("text")).Where(t => t != "")),
        _ => ""
    };

    /// <summary>The most telling argument of a tool call (command, file, pattern, task), else compact JSON.</summary>
    internal static string Summary(JsonElement input)
    {
        if (input.ValueKind == JsonValueKind.String)
        {
            try
            {
                using var d = JsonDocument.Parse(input.GetString()!);
                return Summary(d.RootElement.Clone());
            }
            catch (JsonException) { return Cut(input.GetString()!, 300); }
        }
        foreach (var k in new[] { "command", "cmd", "file_path", "path", "pattern", "url", "query", "description", "prompt" })
        {
            if (input.Get(k) is { ValueKind: not JsonValueKind.Undefined } v)
            {
                return Cut(v.ValueKind == JsonValueKind.Array ? string.Join(" ", v.EnumerateArray().Select(x => x.ToString())) : v.ToString(), 300);
            }
        }

        return Cut(input.ValueKind == JsonValueKind.Undefined ? "" : input.GetRawText(), 300);
    }

    /// <summary>The lines that have one of <paramref name="needs"/>, and the first line that has <paramref name="once"/> (unless it was <paramref name="found"/> before): most of a log is not parsed.</summary>
    internal static IEnumerable<ReadOnlyMemory<byte>> UntilFound(IEnumerable<ReadOnlyMemory<byte>> lines, byte[] once, bool found, params byte[][] needs)
    {
        foreach (var l in lines)
        {
            var first = !found && l.Span.IndexOf(once) >= 0;
            found |= first;
            if (first || Any(l.Span, needs))
            {
                yield return l;
            }
        }
    }

    /// <summary>"mcp__github__create_issue" as "github/create_issue" (<see cref="ItemUse.Server"/>); null: not a server's tool.</summary>
    internal static string? ServerTool(string tool) =>
        tool.StartsWith("mcp__", StringComparison.Ordinal) && tool.IndexOf("__", 5, StringComparison.Ordinal) is > 5 and var at ? tool[5..at] + "/" + tool[(at + 2)..] : null;

    /// <summary>The project of a session whose log names no folder.</summary>
    internal const string NoProject = "(unknown)";

    /// <summary>Last folder of a working directory (either slash style), for grouping usage by project.</summary>
    internal static string ProjectName(string cwd)
    {
        var t = cwd.TrimEnd('/', '\\');
        return t == "" ? NoProject : t[(t.LastIndexOfAny(['/', '\\']) + 1)..];
    }

    internal static string Cut(string s, int max) => s.Length <= max ? s : s[..max] + "…";

    private static readonly string[] _shells = ["bash", "shell", "local_shell", "exec_command", "run_command", "powershell"];

    /// <summary>A tool call step with its full input and a highlighting hint (shell for commands, JSON otherwise).</summary>
    internal static LogEntry ToolCall(string name, JsonElement input, DateTime? time, bool sub)
    {
        if (input.ValueKind == JsonValueKind.String)
        {
            try
            {
                using var d = JsonDocument.Parse(input.GetString()!);
                input = d.RootElement.Clone();
            }
            catch (JsonException) { return new("tool", Cut(input.GetString()!, 300), time, sub, name, ".txt", input.GetString()); }
        }
        if (EditDiff(name, input) is { } diff)
        {
            return new("tool", Summary(input), time, sub, name, ".diff", diff);   // an edit shows what changed
        }

        var shell = _shells.Contains(name.ToLowerInvariant());
        var cmd = input.Get("command");
        var detail = shell && cmd.ValueKind != JsonValueKind.Undefined
            ? (cmd.ValueKind == JsonValueKind.Array ? string.Join(" ", cmd.EnumerateArray().Select(x => x.ToString())) : cmd.ToString())
            : input.ValueKind == JsonValueKind.Undefined ? "" : JsonSerializer.Serialize(input, _pretty);
        return new("tool", Summary(input), time, sub, name, shell ? ".sh" : ".json", detail);
    }

    /// <summary>Claude's Edit, MultiEdit and Write calls as a diff (old lines with -, new lines with +); null for any other call.</summary>
    private static string? EditDiff(string name, JsonElement input)
    {
        var path = input.Str("file_path");
        if (path == "")
        {
            return null;
        }

        static string Change(string oldText, string newText) =>
            Lines("-", oldText) + Lines("+", newText);

        var body = name switch
        {
            "Edit" => "@@\n" + Change(input.Str("old_string"), input.Str("new_string")),
            "Write" => "@@ new content\n" + Change("", input.Str("content")),
            "MultiEdit" when input.Get("edits") is { ValueKind: JsonValueKind.Array } edits =>
                string.Concat(edits.EnumerateArray().Select(x => "@@\n" + Change(x.Str("old_string"), x.Str("new_string")))),
            _ => null
        };
        return body == null ? null : $"--- {path}\n+++ {path}\n" + Cut(body, 20000);
    }

    private static string Lines(string mark, string text) =>
        text == "" ? "" : string.Concat(text.TrimEnd('\n').Split('\n').Select(l => mark + l.TrimEnd('\r') + "\n"));

    private static readonly JsonSerializerOptions _pretty = new()
    {
        WriteIndented = true,
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    /// <summary>Highlighting hint for tool output: the file type a Read returned, else JSON or diff when the text looks like it.</summary>
    internal static string? Detect(string text, string? fileHint)
    {
        if (fileHint != null)
        {
            return fileHint;
        }

        var t = text.TrimStart();
        if (t.StartsWith("diff --git") || t.StartsWith("--- ") || t.StartsWith("@@ ") || t.StartsWith("*** Begin Patch"))
        {
            return ".diff";
        }

        if (t.StartsWith('{') || t.StartsWith('['))
        {
            try
            {
                using var _ = JsonDocument.Parse(t);
                return ".json";
            }
            catch (JsonException) { }
        }

        return null;
    }

    /// <summary>File extension of a tool input's file path (Read/Edit/Write), used to highlight what the tool returned.</summary>
    internal static string? FileHint(JsonElement input) =>
        (input.Str("file_path") is { Length: > 0 } f ? f : input.Str("path")) is { Length: > 0 } p && Path.HasExtension(p) ? Path.GetExtension(p) : null;

    internal static Session Build(List<LogEntry> entries, HashSet<string> models, long input, long output, long peak = 0, long window = 0) =>
        new(entries, models, input, output, entries.FirstOrDefault(e => e.Time != null)?.Time, entries.LastOrDefault(e => e.Time != null)?.Time, peak, window);
}
