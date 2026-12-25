// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Text.RegularExpressions;

namespace AiStackprint.Services;

/// <summary>
/// What Claude Code wrote down for itself about a project (auto memory, code.claude.com/docs/en/memory): <c>~/.claude/projects/&lt;folder&gt;/memory</c>, an index
/// and a file per note. Read-only. A project inside a repository shares the repository's memory, so that folder is used when the project has none of its own.
/// </summary>
public static partial class ClaudeMemory
{
    internal const string IndexName = "MEMORY.md";

    /// <summary>Lines of the index Claude Code loads at launch, at most.</summary>
    public const int MostLines = ClaudeContext.MemoryLines;

    /// <summary>Claude Code's own folder: <c>CLAUDE_CONFIG_DIR</c>, else <c>~/.claude</c>.</summary>
    internal static string Home(string home) => Environment.GetEnvironmentVariable("CLAUDE_CONFIG_DIR") is { Length: > 0 } c ? c : Path.Combine(home, ".claude");

    /// <summary>The folder Claude Code keeps for sessions started in <paramref name="start"/>: every character but letters and digits becomes "-".</summary>
    internal static string ProjectFolder(string claudeHome, string start) => Path.Combine(claudeHome, "projects", NotLetterOrDigit().Replace(start, "-"));

    /// <summary>The project's memory folder; it may not exist.</summary>
    public static string Folder(string project, string home)
    {
        string Memory(string start) => Path.Combine(ProjectFolder(Home(home), start), "memory");
        var own = Memory(project);
        return !Directory.Exists(own) && GitDetails.Root(project) is { } root && Directory.Exists(Memory(root)) ? Memory(root) : own;
    }

    /// <summary>How many files it holds, without reading them.</summary>
    public static int Count(string folder) => Files(folder).Count;

    /// <summary>The files: the index first, then the last changed first.</summary>
    public static List<ClaudeNote> Read(string folder)
    {
        var notes = new List<ClaudeNote>();
        foreach (var file in Files(folder))
        {
            try
            {
                var doc = SkillDoc.Read(file.FullName);
                notes.Add(new(file.FullName, doc.Get("description"), doc.Get("metadata.type") is { Length: > 0 } type ? type : doc.Get("type"), doc.Lines, file.LastWriteTime));
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }   // removed or locked meanwhile: the others still show
        }

        return [.. notes.OrderByDescending(n => n.Index).ThenByDescending(n => n.Modified)];
    }

    /// <summary>How many lines of the index are loaded at launch: the first 200, or those within 25 KB.</summary>
    public static int Loaded(string index)
    {
        var (lines, bytes) = (0, 0);
        foreach (var line in File.ReadLines(index))
        {
            bytes += System.Text.Encoding.UTF8.GetByteCount(line) + 1;
            if (lines == ClaudeContext.MemoryLines || bytes > ClaudeContext.MemoryBytes)
            {
                break;
            }

            lines++;
        }

        return lines;
    }

    private static List<FileInfo> Files(string folder)
    {
        try
        {
            return Directory.Exists(folder) ? [.. new DirectoryInfo(folder).EnumerateFiles("*.md", SearchOption.AllDirectories)] : [];
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return [];
        }
    }

    [GeneratedRegex("[^A-Za-z0-9]")]
    private static partial Regex NotLetterOrDigit();
}
