// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Text.Json;

namespace AiStackprint.Services;

/// <summary>Lines changed: counting the lines of a diff or a file's text, and the kind of a file from its extension.</summary>
public static class LineCount
{
    public const string Code = "Code", Docs = "Docs", Config = "Config and data", Other = "Other";

    /// <summary>The kinds in the order the Kind menu lists them.</summary>
    public static readonly string[] Kinds = [Code, Docs, Config, Other];

    private static readonly HashSet<string> _code = new(StringComparer.OrdinalIgnoreCase)
    {
        ".c", ".h", ".cc", ".cpp", ".hpp", ".cs", ".csx", ".fs", ".vb", ".java", ".kt", ".kts", ".scala", ".groovy", ".go", ".rs", ".swift", ".m", ".mm",
        ".py", ".rb", ".php", ".pl", ".lua", ".r", ".jl", ".dart", ".ex", ".exs", ".erl", ".clj", ".hs", ".ml", ".zig", ".nim",
        ".js", ".jsx", ".mjs", ".cjs", ".ts", ".tsx", ".mts", ".cts", ".vue", ".svelte", ".astro", ".html", ".htm", ".css", ".scss", ".sass", ".less",
        ".sql", ".sh", ".bash", ".zsh", ".fish", ".ps1", ".psm1", ".bat", ".cmd", ".gradle", ".tf", ".proto", ".graphql", ".razor", ".cshtml", ".xaml", ".axaml"
    };

    private static readonly HashSet<string> _docs = new(StringComparer.OrdinalIgnoreCase) { ".md", ".mdx", ".markdown", ".txt", ".rst", ".adoc", ".org", ".tex" };

    private static readonly HashSet<string> _config = new(StringComparer.OrdinalIgnoreCase)
    {
        ".json", ".jsonc", ".jsonl", ".yaml", ".yml", ".toml", ".ini", ".cfg", ".conf", ".env", ".xml", ".csv", ".tsv", ".props", ".targets", ".csproj",
        ".sln", ".slnx", ".editorconfig", ".gitignore", ".gitattributes", ".lock", ".properties", ".plist"
    };

    private static readonly HashSet<string> _codeNames = new(StringComparer.OrdinalIgnoreCase) { "Dockerfile", "Makefile", "Rakefile", "Gemfile", "Justfile" };

    /// <summary>Code, Docs, Config and data or Other, from the file's extension (or a few well-known names such as Dockerfile).</summary>
    public static string KindOf(string path)
    {
        var name = Path.GetFileName(path.Replace('\\', '/'));
        var ext = Path.GetExtension(name);
        if (ext.Length == 0 && name.StartsWith('.'))
        {
            ext = name;   // .gitignore, .env
        }

        return _codeNames.Contains(name) ? Code : _code.Contains(ext) ? Code : _docs.Contains(ext) ? Docs : _config.Contains(ext) ? Config : Other;
    }

    /// <summary>The lines of a file's text; a final line break does not start another line.</summary>
    public static int Lines(string text) => text.Length == 0 ? 0 : text.Count(c => c == '\n') + (text[^1] == '\n' ? 0 : 1);

    /// <summary>Added and removed lines of a unified diff: <c>+</c> and <c>-</c> lines after the first <c>@@</c> (file headers before it are skipped).</summary>
    public static (int Added, int Removed) Diff(string diff)
    {
        int added = 0, removed = 0;
        var inHunk = false;
        foreach (var line in diff.Split('\n'))
        {
            if (line.StartsWith("@@", StringComparison.Ordinal))
            {
                inHunk = true;
            }
            else if (inHunk && line.Length > 0)
            {
                added += line[0] == '+' ? 1 : 0;
                removed += line[0] == '-' ? 1 : 0;
            }
        }
        return (added, removed);
    }

    /// <summary>Added and removed lines of Claude Code's <c>structuredPatch</c>: each hunk's <c>lines</c>, each starting with <c>+</c>, <c>-</c> or a space.</summary>
    public static (int Added, int Removed) Patch(JsonElement hunks)
    {
        int added = 0, removed = 0;
        if (hunks.ValueKind != JsonValueKind.Array)
        {
            return (0, 0);
        }

        foreach (var h in hunks.EnumerateArray())
        {
            if (h.ValueKind != JsonValueKind.Object || !h.TryGetProperty("lines", out var lines) || lines.ValueKind != JsonValueKind.Array)
            {
                continue;
            }

            foreach (var l in lines.EnumerateArray())
            {
                var s = l.ValueKind == JsonValueKind.String ? l.GetString() ?? "" : "";
                added += s.StartsWith('+') ? 1 : 0;
                removed += s.StartsWith('-') ? 1 : 0;
            }
        }
        return (added, removed);
    }

    /// <summary>One row per day, project and file: what the cache keeps.</summary>
    public static List<LineEdit> Sum(IEnumerable<LineEdit> edits) =>
        [.. edits.GroupBy(e => (e.Day, e.Project, e.File)).Select(g => new LineEdit(g.Key.Day, g.Key.Project, g.Key.File, g.Sum(e => e.Added), g.Sum(e => e.Removed)))];
}
