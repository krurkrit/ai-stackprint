// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Collections.Concurrent;
using System.Text.RegularExpressions;

namespace AiStackprint.Services;

/// <summary>
/// The plans Claude Code wrote in plan mode: Markdown files in <c>~/.claude/plans</c>, which do not say the project they are for. A session's log does name
/// its plan (<c>slug</c> on its lines, <c>planFilePath</c> on a plan it hands over), so a plan is found through the sessions; one no session names is left out. Read-only.
/// </summary>
public static partial class ClaudePlans
{
    private const int TitleLines = 20;
    private static readonly char[] _slashes = ['/', '\\'];

    private static readonly ConcurrentDictionary<string, (long Ticks, long Length, HashSet<string> Names)> _names = new(StringComparer.Ordinal);

    public static string Folder(string home) => Path.Combine(ClaudeMemory.Home(home), "plans");

    /// <summary>Whether there is any plan at all, for any project: without one no log needs reading.</summary>
    public static bool Any(string folder) => Files(folder).Count > 0;

    /// <summary>The plans the sessions name, the last changed first.</summary>
    /// <param name="sessions">Session logs, the oldest first: a plan carried into a later session belongs to the first.</param>
    public static List<ClaudePlan> Read(string folder, IEnumerable<string> sessions, CancellationToken ct)
    {
        var left = Files(folder);
        var plans = new List<ClaudePlan>();
        foreach (var log in sessions)
        {
            ct.ThrowIfCancellationRequested();
            if (left.Count == 0)
            {
                break;
            }

            var names = Names(log);
            foreach (var file in left.Where(f => names.Contains(Plan(f.Name))).ToList())
            {
                left.Remove(file);
                plans.Add(new(file.FullName, Title(file), file.LastWriteTime, log));
            }
        }

        return [.. plans.OrderByDescending(p => p.Modified)];
    }

    /// <summary>The plan's name: the file's, without the part a sub-agent's own plan adds (<c>-agent-&lt;id&gt;</c>).</summary>
    private static string Plan(string file) => AgentPart().Replace(Path.GetFileNameWithoutExtension(file), "");

    private static List<FileInfo> Files(string folder)
    {
        try
        {
            return Directory.Exists(folder) ? [.. new DirectoryInfo(folder).EnumerateFiles("*.md")] : [];
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return [];
        }
    }

    /// <summary>The plan names in a log, read again only when it changed.</summary>
    private static HashSet<string> Names(string log)
    {
        try
        {
            var info = new FileInfo(log);
            if (_names.TryGetValue(log, out var had) && had.Ticks == info.LastWriteTimeUtc.Ticks && had.Length == info.Length)
            {
                return had.Names;
            }

            var names = new HashSet<string>(StringComparer.Ordinal);
            using var stream = new FileStream(log, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            using var reader = new StreamReader(stream);
            while (reader.ReadLine() is { } line)
            {
                // A key of the log itself: inside a message's text the quotes are escaped, so talk about a plan does not match
                foreach (Match m in Key().Matches(line))
                {
                    names.Add(Plan(m.Groups[1].Value[(m.Groups[1].Value.LastIndexOfAny(_slashes) + 1)..]));
                }
            }

            _names[log] = (info.LastWriteTimeUtc.Ticks, info.Length, names);
            return names;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return [];
        }
    }

    private static string Title(FileInfo file)
    {
        try
        {
            return File.ReadLines(file.FullName).Take(TitleLines).FirstOrDefault(l => l.StartsWith("# ", StringComparison.Ordinal))?[2..].Trim() is { Length: > 0 } title ? title : file.Name;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return file.Name;
        }
    }

    [GeneratedRegex("\"(?:slug|planFilePath)\":\"((?:[^\"\\\\]|\\\\.)*)\"", RegexOptions.None, 1000)]
    private static partial Regex Key();

    [GeneratedRegex("-agent-[0-9a-z]+$", RegexOptions.None, 1000)]
    private static partial Regex AgentPart();
}
