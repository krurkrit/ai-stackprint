// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Collections.Concurrent;
using System.Text.Json;

using AiStackprint.Models;

namespace AiStackprint.Services;

/// <summary>
/// The project a log belongs to in an app's side menu: the folder its session ran in, read from the start of the log. A session that ran in no
/// project (the home folder, or a folder the app made for a chat) is a chat. Read-only.
/// </summary>
public static class SessionFolder
{
    /// <summary>What <see cref="Of"/> returns for a chat.</summary>
    public const string Chat = "";

    private const int Lines = 50;

    private static readonly ConcurrentDictionary<string, string> _folders = new(StringComparer.Ordinal);   // a session keeps the folder it started in
    private static readonly ConcurrentDictionary<string, (long Ticks, long Length)> _silent = new(StringComparer.Ordinal);

    /// <summary>The project's folder, <see cref="Chat"/>, or null when the log does not say (a text log).</summary>
    public static string? Of(LogFile f)
    {
        if (f.Project != null)
        {
            return f.Project;
        }

        return Start(f) is { } cwd ? Project(cwd) : null;
    }

    /// <summary>The folder the session was started in, as the log writes it (a worktree or a folder inside the project stays what it is); null when the log does not say.</summary>
    public static string? Start(LogFile f)
    {
        if (!f.Path.EndsWith(".jsonl", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        if (!_folders.TryGetValue(f.Path, out var cwd))
        {
            // A log that names no folder is asked again only when it has changed: a new session may not have written it yet
            var stamp = (f.Modified.Ticks, f.Size);
            if (_silent.TryGetValue(f.Path, out var had) && had == stamp)
            {
                return null;
            }

            cwd = Read(f.Path);
            if (cwd == null)
            {
                _silent[f.Path] = stamp;
                return null;
            }

            _folders[f.Path] = cwd;
        }

        return cwd;
    }

    /// <summary>A Claude worktree counts as its repository; chat folders as <see cref="Chat"/>.</summary>
    private static string Project(string cwd)
    {
        var path = cwd.Replace('\\', '/').TrimEnd('/');
        var home = PathUtil.Home.Replace('\\', '/').TrimEnd('/');
        var temp = Path.GetTempPath().Replace('\\', '/').TrimEnd('/');
        var ignoreCase = StringComparison.OrdinalIgnoreCase;
        if (path.Equals(home, ignoreCase)
            || path.StartsWith(home + "/Documents/Codex/", ignoreCase)
            || path.Contains("/scratch-workspaces/", ignoreCase)
            || (path.StartsWith(temp + "/", ignoreCase) && path.EndsWith("/scratchpad", ignoreCase)))
        {
            return Chat;
        }

        var worktree = path.IndexOf("/.claude/worktrees/", ignoreCase);
        return (worktree > 0 ? path[..worktree] : path).Replace('/', Path.DirectorySeparatorChar);
    }

    private static string? Read(string path)
    {
        try
        {
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            using var reader = new StreamReader(stream);
            for (var i = 0; i < Lines && reader.ReadLine() is { } line; i++)
            {
                if (line.Contains("\"cwd\"", StringComparison.Ordinal) && Cwd(line) is { Length: > 0 } cwd)
                {
                    return cwd;
                }
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }

        return null;
    }

    /// <summary>Claude writes <c>cwd</c> on a record, Codex inside its payload.</summary>
    private static string? Cwd(string line)
    {
        try
        {
            using var doc = JsonDocument.Parse(line);
            var root = doc.RootElement;
            return root.Str("cwd") is { Length: > 0 } own ? own : root.Get("payload").Str("cwd");
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
