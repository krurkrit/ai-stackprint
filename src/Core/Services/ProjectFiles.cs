// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>The files of a project folder, for checks that need them. Read-only.</summary>
public static class ProjectFiles
{
    private static readonly HashSet<string> _skip = new(StringComparer.OrdinalIgnoreCase)
    {
        ".git", ".hg", ".svn", ".vs", ".idea", "node_modules", "bin", "obj", "dist", "build", "target", "venv", ".venv", "__pycache__", ".next", ".nuxt", ".gradle", ".turbo",
    };

    private static readonly FileAttributes _skipped = PathUtil.Skipped;

    private static readonly TimeSpan _keep = TimeSpan.FromSeconds(30);
    private static readonly Dictionary<(string, int), (DateTime At, Lazy<(List<string> Files, bool Complete)> Listing)> _recent = [];

    /// <summary>
    /// Paths relative to <paramref name="project"/>, with /; version control, dependency and build folders skipped. The checks of one scan ask for the same list
    /// several times (each rule set, in parallel): a list is walked once and kept for 30 seconds, or until <see cref="Forget"/> (a new scan).
    /// The list returned is shared: do not change it.
    /// </summary>
    /// <param name="complete">False when the project has more than <paramref name="max"/> files and the list stops there.</param>
    public static List<string> List(string project, out bool complete, int max)
    {
        Lazy<(List<string> Files, bool Complete)> listing;
        lock (_recent)
        {
            var key = (Path.GetFullPath(project), max);
            if (!_recent.TryGetValue(key, out var hit) || DateTime.UtcNow - hit.At > _keep)
            {
                hit = (DateTime.UtcNow, new(() =>
                {
                    var l = Walk(project, out var c, max);
                    return (l, c);
                }));
                _recent[key] = hit;
            }

            listing = hit.Listing;
        }

        (var files, complete) = listing.Value;
        return files;
    }

    public static List<string> List(string project, out bool complete) => List(project, out complete, 20_000);

    /// <summary>Drops the kept lists: the next ask walks the folder again.</summary>
    public static void Forget() { lock (_recent) { _recent.Clear(); } }

    /// <summary>
    /// One native pass over the folder tree (a folder per call and a relative-path call per file took 0.8 s for 20,000 files; this takes about 0.2 s).
    /// Hidden (Windows only) and system files and unreadable folders are skipped.
    /// </summary>
    private static List<string> Walk(string project, out bool complete, int max)
    {
        var res = new List<string>();
        var root = Path.TrimEndingDirectorySeparator(project).Length + 1;
        var files = new System.IO.Enumeration.FileSystemEnumerable<string>(project,
            (ref System.IO.Enumeration.FileSystemEntry e) => string.Concat(e.Directory.Length > root ? string.Concat(e.Directory[root..], "/") : "", e.FileName).Replace('\\', '/'),
            new EnumerationOptions
            {
                RecurseSubdirectories = true,
                IgnoreInaccessible = true,
                AttributesToSkip = _skipped
            })
        {
            ShouldIncludePredicate = (ref System.IO.Enumeration.FileSystemEntry e) => !e.IsDirectory,
            ShouldRecursePredicate = (ref System.IO.Enumeration.FileSystemEntry e) => !_skip.Contains(e.FileName.ToString())
        };
        complete = true;
        try
        {
            foreach (var f in files)
            {
                if (res.Count >= max)
                {
                    complete = false;
                    return res;
                }

                res.Add(f);
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }

        return res;
    }
}
