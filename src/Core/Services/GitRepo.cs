// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Text.RegularExpressions;

namespace AiStackprint.Services;

/// <summary>
/// A folder that is a git clone, read from its <c>.git</c> files only (git is never run): the branch it is on, its commit, and the remote that branch follows.
/// </summary>
/// <param name="Folder">The working folder.</param>
/// <param name="GitDir">Its git folder (<c>.git</c>, or where a <c>.git</c> file points).</param>
/// <param name="Branch">The local branch; null when not on one (a detached HEAD).</param>
/// <param name="Commit">The full commit id HEAD is at; null when it cannot be read.</param>
/// <param name="Remote">The remote's address, without any user name or password in it; null when there is none.</param>
/// <param name="Upstream">The remote branch it follows (the local branch's name when none is set).</param>
public sealed partial record GitRepo(string Folder, string GitDir, string? Branch, string? Commit, string? Remote, string? Upstream)
{
    /// <summary>The folder's clone, or null when it has no <c>.git</c> of its own (a folder inside a bigger clone does not count).</summary>
    public static GitRepo? Read(string folder)
    {
        try
        {
            var dotgit = Path.Combine(folder, ".git");
            string gitDir;
            if (Directory.Exists(dotgit))
            {
                gitDir = dotgit;
            }
            else if (File.Exists(dotgit) && File.ReadAllText(dotgit).Trim() is { } link && link.StartsWith("gitdir:", StringComparison.Ordinal))
            {
                gitDir = Path.GetFullPath(Path.Combine(folder, link[7..].Trim()));   // a worktree or submodule
            }
            else
            {
                return null;
            }

            var common = File.Exists(Path.Combine(gitDir, "commondir")) ? Path.GetFullPath(Path.Combine(gitDir, File.ReadAllText(Path.Combine(gitDir, "commondir")).Trim())) : gitDir;
            var head = File.ReadAllText(Path.Combine(gitDir, "HEAD")).Trim();
            string? branch = null, commit;
            if (head.StartsWith("ref: refs/heads/", StringComparison.Ordinal))
            {
                branch = head["ref: refs/heads/".Length..];
                commit = Ref(common, "refs/heads/" + branch);
            }
            else
            {
                commit = Sha().IsMatch(head) ? head.ToLowerInvariant() : null;
            }

            var config = Config(Path.Combine(common, "config"));
            var remoteName = branch != null && config.TryGetValue($"branch \"{branch}\".remote", out var r) ? r : "origin";
            var upstream = branch != null && config.TryGetValue($"branch \"{branch}\".merge", out var m) && m.StartsWith("refs/heads/", StringComparison.Ordinal) ? m["refs/heads/".Length..] : branch;
            var url = config.TryGetValue($"remote \"{remoteName}\".url", out var u) ? WithoutUser(u) : null;
            return new GitRepo(folder, gitDir, branch, commit, url, upstream);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    /// <summary>"github.com/acme/skills": the remote as shown (no scheme, no .git, no user).</summary>
    public string? Shown
    {
        get
        {
            if (Remote == null)
            {
                return null;
            }

            var s = ShownRemote().Replace(Remote, "").Replace(':', '/').TrimEnd('/');   // no scheme or user; git@host:path → host/path
            return s.EndsWith(".git", StringComparison.OrdinalIgnoreCase) ? s[..^4] : s;
        }
    }

    /// <summary>The GitHub owner and repository of the remote; null for any other host or a name that does not look like one.</summary>
    public (string Owner, string Repo)? GitHub => Remote != null && GitHubRemote().Match(Remote) is { Success: true } g && g.Groups[2].Value.Trim('.').Length > 0
        ? (g.Groups[1].Value, g.Groups[2].Value) : null;

    /// <summary>The commit id as shown: its first 7 characters.</summary>
    public static string Short(string? sha) => sha is { Length: > 7 } ? sha[..7] : sha ?? "–";

    /// <summary>A branch name that is safe to put in a URL path.</summary>
    public static bool SafeBranch(string? name) => name != null && BranchName().IsMatch(name) && !name.Contains("..", StringComparison.Ordinal);

    private static string? Ref(string gitDir, string name)
    {
        var file = Path.Combine(gitDir, name.Replace('/', Path.DirectorySeparatorChar));
        if (File.Exists(file) && File.ReadAllText(file).Trim() is var loose && Sha().IsMatch(loose))
        {
            return loose.ToLowerInvariant();
        }

        var packed = Path.Combine(gitDir, "packed-refs");
        return File.Exists(packed)
            ? File.ReadLines(packed).Select(l => l.Split(' ', 2)).Where(p => p.Length == 2 && p[1].Trim() == name && Sha().IsMatch(p[0])).Select(p => p[0].ToLowerInvariant()).FirstOrDefault()
            : null;
    }

    /// <summary>The config file as "section \"sub\".key" → value (later values win; includes are not followed).</summary>
    internal static Dictionary<string, string> Config(string file)
    {
        var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (!File.Exists(file))
        {
            return values;
        }

        var section = "";
        foreach (var raw in File.ReadLines(file))
        {
            var line = raw.Trim();
            if (line.StartsWith('[') && line.EndsWith(']'))
            {
                section = line[1..^1].Trim();
            }
            else if (line.Length > 0 && line[0] is not ('#' or ';') && line.IndexOf('=') is > 0 and var eq)
            {
                values[$"{section}.{line[..eq].Trim()}"] = line[(eq + 1)..].Trim().Trim('"');
            }
        }

        return values;
    }

    /// <summary>Takes a user name and password out of an address (https://user:token@host/… → https://host/…), so neither is shown or kept.</summary>
    internal static string WithoutUser(string url) => UserInfo().Replace(url, "$1");

    [GeneratedRegex("^[0-9a-fA-F]{40}([0-9a-fA-F]{24})?$")]
    private static partial Regex Sha();

    [GeneratedRegex(@"^([a-z][a-z0-9+.-]*://)[^/@]+@", RegexOptions.IgnoreCase)]
    private static partial Regex UserInfo();

    [GeneratedRegex(@"^([a-z][a-z0-9+.-]*://)?([^/@]+@)?", RegexOptions.IgnoreCase)]
    private static partial Regex ShownRemote();

    [GeneratedRegex(@"^(?:https://|ssh://git@|git@|git://)github\.com[:/]([A-Za-z0-9-]{1,39})/([A-Za-z0-9._-]{1,100}?)(?:\.git)?/?$", RegexOptions.IgnoreCase)]
    private static partial Regex GitHubRemote();

    [GeneratedRegex(@"^[A-Za-z0-9._/-]{1,200}$")]
    private static partial Regex BranchName();
}
