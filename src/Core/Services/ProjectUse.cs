// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;

namespace AiStackprint.Services;

/// <summary>
/// What the AI apps did in one project: its sessions, found by the folder each was started in (a folder inside the project and a Claude worktree of it
/// count; another folder of the same name does not), and use that is no session file. Read-only.
/// </summary>
/// <param name="Sessions">The sessions whose logs are still on disk, the last used first.</param>
/// <param name="Other">Use without a session of its own: a database that holds many sessions, and days only the <see cref="UsageArchive"/> still has (both know the project by its folder's name alone).</param>
/// <param name="Kept">The days that come from the archive.</param>
public sealed record ProjectUse(IReadOnlyList<ProjectSession> Sessions, IReadOnlyList<UsageBucket> Other, IReadOnlySet<DateOnly> Kept)
{
    public static readonly ProjectUse Empty = new([], [], new HashSet<DateOnly>());

    private static readonly string _agents = System.IO.Path.DirectorySeparatorChar + "subagents" + System.IO.Path.DirectorySeparatorChar;

    public IEnumerable<UsageBucket> Buckets => Sessions.SelectMany(s => s.Buckets).Concat(Other);

    public IEnumerable<LineEdit> Edits => Sessions.SelectMany(s => s.Edits);

    /// <summary>Input, output and cache writes.</summary>
    public static long TokensOf(IEnumerable<UsageBucket> buckets) => buckets.Sum(b => b.Input + b.Output + b.CacheWrite);

    /// <summary>The same, from <paramref name="first"/> on: a session with no reply since then is left out.</summary>
    public ProjectUse Since(DateOnly first) => new(
        [.. Sessions.Select(s => s with { Buckets = [.. s.Buckets.Where(b => b.Day >= first)], Edits = [.. s.Edits.Where(e => e.Day >= first)] }).Where(s => s.Buckets.Count > 0)],
        [.. Other.Where(b => b.Day >= first)], Kept.Where(d => d >= first).ToHashSet());

    /// <summary>One project's use by the apps in <paramref name="defs"/> since a day. <paramref name="projects"/>: every known project, so a session goes to the nearest one.</summary>
    public static ProjectUse Of(string project, IEnumerable<AppDefinition> defs, IReadOnlyList<string> projects, DateTime since, CancellationToken ct, UsageArchive? archive = null) =>
        All([project], defs.ToList().ConvertAll(d => (d, (IReadOnlySet<string>?)null)), projects, since, ct, archive).GetValueOrDefault(project) ?? Empty;

    /// <summary>The use of each project in <paramref name="wanted"/>; every log is looked at once.</summary>
    /// <param name="defs">The apps, each with the projects it is counted for (null: all).</param>
    public static Dictionary<string, ProjectUse> All(IReadOnlyCollection<string> wanted, IReadOnlyList<(AppDefinition Def, IReadOnlySet<string>? For)> defs, IReadOnlyList<string> projects,
        DateTime since, CancellationToken ct, UsageArchive? archive = null)
    {
        var first = DateOnly.FromDateTime(since);
        var sessions = wanted.ToDictionary(p => p, _ => new List<ProjectSession>());
        var other = wanted.ToDictionary(p => p, _ => new List<UsageBucket>());
        var kept = wanted.ToDictionary(p => p, _ => new HashSet<DateOnly>());
        foreach (var (def, only) in defs.Where(d => UsageStats.Supports(d.Def)))
        {
            var all = LogReader.Find(def, projects, usage: true, int.MaxValue).Where(f => LogParsers.Find(f.Format) != null).ToList();
            var mine = wanted.Where(p => only?.Contains(p) ?? true).ToList();
            foreach (var (project, files) in Owned(all.Where(f => f.Modified >= since), all, projects))
            {
                ct.ThrowIfCancellationRequested();
                if (mine.Contains(project) && Session(def.Id, files, first) is { } session)
                {
                    sessions[project].Add(session);
                }
            }

            foreach (var db in all.Where(f => LogParsers.Find(f.Format)!.WholeFile && f.Modified >= since).Select(UsageStats.ReadOne).OfType<UsageStats.Parsed>())
            {
                foreach (var p in mine)
                {
                    other[p].AddRange(db.Buckets.Where(b => b.Day >= first && Named(b.Project, p)));
                }
            }

            Archived(def.Id, all, mine, first, archive, sessions, other, kept);
        }

        UsageStats.Flush();
        return wanted.ToDictionary(p => p, p => new ProjectUse([.. sessions[p].OrderByDescending(s => s.End)], other[p], kept[p]));
    }

    private static bool Named(string name, string project) => string.Equals(name, LogParsers.ProjectName(project), StringComparison.OrdinalIgnoreCase);

    /// <summary>The session files by project, each with its sub-agents' files (<c>&lt;session&gt;/subagents/agent-….jsonl</c>); the session's own file is the first.</summary>
    private static IEnumerable<(string Project, List<LogFile> Files)> Owned(IEnumerable<LogFile> read, List<LogFile> all, IReadOnlyList<string> projects)
    {
        var byPath = new Dictionary<string, LogFile>(StringComparer.OrdinalIgnoreCase);
        foreach (var f in all)
        {
            byPath[f.Path] = f;
        }

        foreach (var g in read.Where(f => !LogParsers.Find(f.Format)!.WholeFile).GroupBy(f => SessionPath(f.Path), StringComparer.OrdinalIgnoreCase))
        {
            var main = byPath.GetValueOrDefault(g.Key) ?? g.First();   // only sub-agents wrote since then, or the session's own file is gone
            if (SessionFolder.Of(main) is { Length: > 0 } folder && ProjectStore.Owner(folder, projects) is { } project)
            {
                yield return (project, [main, .. g.Where(f => f.Path != main.Path)]);
            }
        }
    }

    /// <summary>The log of the session a sub-agent's file belongs to; any other path as it is.</summary>
    internal static string SessionPath(string path) =>
        path.LastIndexOf(_agents, StringComparison.OrdinalIgnoreCase) is > 0 and var at ? path[..at] + System.IO.Path.GetExtension(path) : path;

    private static ProjectSession? Session(string app, List<LogFile> files, DateOnly first)
    {
        var read = files.Select(UsageStats.ReadOne).OfType<UsageStats.Parsed>().ToList();
        var buckets = read.SelectMany(r => r.Buckets).Where(b => b.Day >= first).ToList();
        var spans = read.Select(r => r.Span).OfType<SessionSpan>().ToList();
        if (buckets.Count == 0 || spans.Count == 0)
        {
            return null;
        }

        var main = files[0];
        var own = UsageStats.ReadOne(main);
        return new(app, main.Path, SessionFolder.Start(main) ?? main.Project, main.Account, spans.Min(s => s.Start), spans.Max(s => s.End), (own?.Span ?? spans[0]).Active, buckets,
            [.. read.SelectMany(r => r.Edits ?? []).Where(e => e.Day >= first).Select(e => e with { Session = main.Path })], own?.Efforts);
    }

    /// <summary>
    /// Adds the days before the app's oldest log that the archive still has, unless a session here still covers the day. Later days are the logs' alone: the
    /// archive knows only folder names, and would add another folder's use.
    /// </summary>
    private static void Archived(string app, List<LogFile> all, List<string> projects, DateOnly first, UsageArchive? archive, Dictionary<string, List<ProjectSession>> sessions,
        Dictionary<string, List<UsageBucket>> other, Dictionary<string, HashSet<DateOnly>> kept)
    {
        var before = all.Count == 0 ? DateOnly.FromDateTime(DateTime.Today) : DateOnly.FromDateTime(all.Min(f => f.Modified));
        if (archive == null || before <= first)
        {
            return;
        }

        var days = archive.Read(app, first, before.AddDays(-1)).Buckets;
        foreach (var p in projects)
        {
            var covered = sessions[p].Where(s => s.App == app).SelectMany(s => s.Buckets).Select(b => b.Day).ToHashSet();
            var mine = days.Where(b => Named(b.Project, p) && !covered.Contains(b.Day)).ToList();
            other[p].AddRange(mine);
            kept[p].UnionWith(mine.Select(b => b.Day));
        }
    }
}
