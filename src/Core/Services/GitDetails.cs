// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.IO.Compression;
using System.Text;

namespace AiStackprint.Services;

/// <summary>
/// What a project's Git card shows, read from the <c>.git</c> files only (git is never run, so changed files are not counted): the branch and the remote
/// branch it follows, the last commit's subject and time (from its object file, else from the HEAD log; a commit inside a pack file has neither), the
/// remote, and the linked worktrees.
/// </summary>
/// <param name="Repo">The repository: the project folder's own, or the nearest one above it.</param>
/// <param name="Follows">"origin/main"; null when the branch follows none.</param>
/// <param name="Subject">The first line of the last commit's message; null when it cannot be read.</param>
/// <param name="Worktrees">The other linked worktrees whose folder exists.</param>
public sealed record GitDetails(GitRepo Repo, string? Follows, string? Subject, DateTime? When, IReadOnlyList<GitWorktree> Worktrees)
{
    private const int MaxCommit = 64 << 10;

    /// <summary>The details of the repository <paramref name="folder"/> is in; null when it is in none.</summary>
    public static GitDetails? Read(string folder) => Nearest(folder) is { } repo ? Of(repo) : null;

    /// <summary>The top folder of the repository <paramref name="folder"/> is in; null when it is in none.</summary>
    internal static string? Root(string folder) => Nearest(folder)?.Folder;

    /// <summary>The repository of the folder itself, or of the nearest folder above it.</summary>
    internal static GitRepo? Nearest(string folder)
    {
        for (var dir = Path.GetFullPath(folder); dir != null; dir = Path.GetDirectoryName(dir))
        {
            if (GitRepo.Read(dir) is { } repo)
            {
                return repo;
            }
        }

        return null;
    }

    private static GitDetails Of(GitRepo repo)
    {
        try
        {
            var common = Common(repo.GitDir);
            var (subject, when) = repo.Commit is { } sha ? FromObject(common, sha) ?? FromLog(repo.GitDir, sha) ?? (null, null) : (null, null);
            return new(repo, FollowsOf(repo, common), subject, when, WorktreesOf(repo, common));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return new(repo, null, null, null, []);
        }
    }

    /// <summary>The git folder shared by all worktrees: a linked one names it in <c>commondir</c>.</summary>
    private static string Common(string gitDir)
    {
        var file = Path.Combine(gitDir, "commondir");
        return File.Exists(file) ? Path.GetFullPath(Path.Combine(gitDir, File.ReadAllText(file).Trim())) : gitDir;
    }

    private static string? FollowsOf(GitRepo repo, string common)
    {
        if (repo.Branch == null)
        {
            return null;
        }

        var config = GitRepo.Config(Path.Combine(common, "config"));
        const string heads = "refs/heads/";
        return config.TryGetValue($"branch \"{repo.Branch}\".remote", out var remote) && config.TryGetValue($"branch \"{repo.Branch}\".merge", out var merge) && merge.StartsWith(heads, StringComparison.Ordinal)
            ? (remote == "." ? "" : remote + "/") + merge[heads.Length..] : null;
    }

    /// <summary>A loose commit object: "commit N\0", header lines, an empty line, the message.</summary>
    private static (string? Subject, DateTime? When)? FromObject(string common, string sha)
    {
        var file = Path.Combine(common, "objects", sha[..2], sha[2..]);
        if (!File.Exists(file))
        {
            return null;
        }

        try
        {
            using var stream = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            using var zlib = new ZLibStream(stream, CompressionMode.Decompress);
            var buffer = new byte[MaxCommit];
            var text = Encoding.UTF8.GetString(buffer, 0, zlib.ReadAtLeast(buffer, buffer.Length, throwOnEndOfStream: false));
            var body = text.IndexOf('\0') + 1;
            if (!text.StartsWith("commit ", StringComparison.Ordinal) || body == 0 || text.IndexOf("\n\n", body, StringComparison.Ordinal) is not (> 0 and var gap))
            {
                return null;
            }

            var committer = text[body..gap].Split('\n').FirstOrDefault(l => l.StartsWith("committer ", StringComparison.Ordinal));
            return (Line(text[(gap + 2)..]), committer == null ? null : Time(committer));
        }
        catch (InvalidDataException)
        {
            return null;   // a damaged object
        }
    }

    /// <summary>The line of the HEAD log that made this commit here: "old new Name &lt;mail&gt; time zone\tcommit: subject". A checkout or a pull says nothing about the commit.</summary>
    private static (string? Subject, DateTime? When)? FromLog(string gitDir, string sha)
    {
        var file = Path.Combine(gitDir, "logs", "HEAD");
        if (!File.Exists(file))
        {
            return null;
        }

        foreach (var line in File.ReadLines(file).Reverse())
        {
            var tab = line.IndexOf('\t');
            if (tab < 0 || !line[..tab].Contains($" {sha} ", StringComparison.OrdinalIgnoreCase) || !line[(tab + 1)..].StartsWith("commit", StringComparison.Ordinal))
            {
                continue;
            }

            var colon = line.IndexOf(": ", tab, StringComparison.Ordinal);
            return (colon < 0 ? null : Line(line[(colon + 2)..]), Time(line[..tab]));
        }

        return null;
    }

    private static string? Line(string message) => message.TrimStart().Split('\n')[0].Trim() is { Length: > 0 } first ? LogParsers.Cut(first, 200) : null;

    /// <summary>The time at the end of a "Name &lt;mail&gt; seconds zone" line, local.</summary>
    private static DateTime? Time(string line)
    {
        var parts = line.TrimEnd().Split(' ');
        return parts.Length > 1 && long.TryParse(parts[^2], out var seconds) && seconds is > 0 and < 253402300799
            ? DateTimeOffset.FromUnixTimeSeconds(seconds).LocalDateTime : null;
    }

    private static List<GitWorktree> WorktreesOf(GitRepo repo, string common)
    {
        var found = new List<GitWorktree>();
        var root = Path.Combine(common, "worktrees");
        foreach (var dir in Directory.Exists(root) ? Directory.GetDirectories(root) : [])
        {
            var link = Path.Combine(dir, "gitdir");   // the path of the worktree's own .git file
            if (!File.Exists(link) || Path.GetDirectoryName(Path.GetFullPath(Path.Combine(dir, File.ReadAllText(link).Trim()))) is not { } folder
                || !Directory.Exists(folder) || ProjectStore.Same(folder, repo.Folder))
            {
                continue;   // removed without git worktree prune, or this one
            }

            found.Add(new(folder, GitRepo.Read(folder)?.Branch));
        }

        return [.. found.OrderBy(w => w.Folder, StringComparer.OrdinalIgnoreCase)];
    }
}
