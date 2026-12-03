// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;

namespace AiStackprint.Services;

/// <summary>
/// Watches what a scan reads (the apps' folders, skill, plugin, command and agent folders and config files, at user level and in each project) and calls
/// back once nothing has changed for a moment, so the app scans again only when something changed instead of checking on a timer. Only the operating
/// system's change notices: no file is read here. Log files are not watched (the Logs page has its own watcher). A folder that does not exist yet is
/// watched through the nearest one that does, for its name. In a project only the folders named in the app list are watched, not the whole tree, so a
/// monorepo's new sub-folder is found by the next scan.
/// </summary>
public sealed class ScanWatcher : IDisposable
{
    /// <summary>A folder to watch; <paramref name="Name"/> null: everything in it (and below when <paramref name="Deep"/>), else only that entry's name.</summary>
    public readonly record struct Target(string Folder, string? Name, bool Deep);

    private static readonly StringComparer _paths = OperatingSystem.IsLinux() ? StringComparer.Ordinal : StringComparer.OrdinalIgnoreCase;   // Windows and macOS names ignore case

    private static readonly char[] _separators = [Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar];

    private readonly List<FileSystemWatcher> _watchers = [];
    private readonly Timer _timer;
    private readonly TimeSpan _quiet;
    private readonly Action _changed;
    private readonly bool _skipBuilds;
    private volatile bool _closed;

    /// <param name="changed">Called on a pool thread, <paramref name="quiet"/> after the last change seen.</param>
    /// <param name="skipBuilds">Changes inside node_modules, .git, bin, obj and the like do not count (a project's whole tree is watched).</param>
    public ScanWatcher(IReadOnlyList<Target> targets, Action changed, TimeSpan quiet, bool skipBuilds = false)
    {
        _skipBuilds = skipBuilds;
        Targets = targets;
        _changed = changed;
        _quiet = quiet;
        _timer = new Timer(_ => { if (!_closed) { _changed(); } });
        foreach (var g in targets.GroupBy(t => t.Folder, _paths))
        {
            Watch(g.Key, [.. g]);
        }
    }

    public IReadOnlyList<Target> Targets { get; }

    /// <summary>How many folders are watched (a folder that could not be watched is left out).</summary>
    public int Count => _watchers.Count;

    private void Watch(string folder, List<Target> targets)
    {
        var all = targets.Any(t => t.Name == null);
        var names = targets.Where(t => t.Name != null).Select(t => t.Name!).ToHashSet(_paths);
        try
        {
            var w = new FileSystemWatcher(folder)
            {
                IncludeSubdirectories = targets.Any(t => t.Deep),
                NotifyFilter = NotifyFilters.FileName | NotifyFilters.DirectoryName | NotifyFilters.LastWrite | NotifyFilters.Size
            };
            void On(string? path) { if (path != null && Relevant(folder, path, all, names, _skipBuilds)) { Poke(); } }
            w.Created += (_, e) => On(e.FullPath);
            w.Deleted += (_, e) => On(e.FullPath);
            w.Changed += (_, e) => { if (!Directory.Exists(e.FullPath)) { On(e.FullPath); } };   // a folder's own time changes whenever something in it does: the files say what
            w.Renamed += (_, e) => { On(e.OldFullPath); On(e.FullPath); };
            w.Error += (_, _) => Poke();   // too many changes at once: some were missed, so scan
            w.EnableRaisingEvents = true;
            _watchers.Add(w);
        }
        catch (Exception e) when (e is IOException or ArgumentException or UnauthorizedAccessException or PlatformNotSupportedException) { }   // gone meanwhile, or no more watches: the next scan still finds it
    }

    private static bool Relevant(string folder, string path, bool all, HashSet<string> names, bool skipBuilds)
    {
        if (path.StartsWith(Path.TrimEndingDirectorySeparator(DataFolder.Root) + Path.DirectorySeparatorChar, _paths == StringComparer.Ordinal ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase))
        {
            return false;   // this app's own files (a project or app folder that holds the data folder): its caches must not start a check again
        }

        var parts = Path.GetRelativePath(folder, path).Split(_separators);
        if (skipBuilds && parts.Any(Scanner.Skipped))
        {
            return false;   // node_modules, .git, bin, obj…: a build or a fetch, nothing a scan reads
        }

        return all || names.Contains(parts[0]);
    }

    private void Poke()
    {
        if (!_closed)
        {
            _timer.Change(_quiet, Timeout.InfiniteTimeSpan);   // every change starts the wait again: one call after a burst
        }
    }

    public void Dispose()
    {
        _closed = true;
        _timer.Dispose();
        foreach (var w in _watchers)
        {
            w.Dispose();
        }

        _watchers.Clear();
    }

    /// <summary>What to watch for these apps and projects.</summary>
    public static List<Target> For(IEnumerable<AppDefinition> defs, IEnumerable<string> projects)
    {
        var list = new List<Target>();
        var projectList = projects.ToList();
        void Each(string level, string path, string? os, bool deep)
        {
            if (!PathUtil.OsMatches(os))
            {
                return;
            }

            if (!Scanner.InProject(level))
            {
                Add(list, PathUtil.Expand(path), deep, null);
                return;
            }

            foreach (var p in projectList)
            {
                Add(list, Path.Combine(p, path.Replace('/', Path.DirectorySeparatorChar)), deep, p);
            }
        }

        foreach (var d in defs)
        {
            foreach (var p in d.Detect)
            {
                Add(list, PathUtil.Expand(p), false, null);   // installed or removed
            }

            if (d.PluginManifest != null)
            {
                Add(list, PathUtil.Expand(d.PluginManifest), true, null);
            }

            d.Skills.ForEach(s => Each(s.Level, s.Path, s.Os, true));
            d.Plugins.ForEach(s => Each(s.Level, s.Path, s.Os, true));
            d.Configs.ForEach(c => Each(c.Level, c.Path, c.Os, true));
            foreach (var (s, _) in Scanner.Parts(d))
            {
                Each(s.Level, s.Path, s.Os, true);
            }
        }

        return [.. list.Distinct()];
    }

    /// <summary>A folder: everything below it (<paramref name="deep"/>) or its name in its parent; a file: its name; missing: the first missing name in the nearest folder that exists (not above <paramref name="stop"/>).</summary>
    private static void Add(List<Target> list, string path, bool deep, string? stop)
    {
        path = Path.TrimEndingDirectorySeparator(path);
        if (Directory.Exists(path))
        {
            list.Add(deep ? new(path, null, true) : new(Path.GetDirectoryName(path) ?? path, Path.GetFileName(path), false));
            return;
        }

        var child = path;
        var parent = Path.GetDirectoryName(path);
        while (parent != null && !Directory.Exists(parent))
        {
            child = parent;
            parent = Path.GetDirectoryName(parent);
        }

        if (parent != null && (stop == null || parent.Length >= Path.TrimEndingDirectorySeparator(stop).Length))
        {
            list.Add(new(parent, Path.GetFileName(child), false));
        }
    }
}
