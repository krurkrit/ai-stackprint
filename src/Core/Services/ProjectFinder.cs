// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;

namespace AiStackprint.Services;

/// <summary>
/// Finds the folders you already work in with your AI apps: where their session logs say they ran (<see cref="SessionFolder"/>: a worktree counts as its
/// repository, a chat as none). Only the start of each log is read. Read-only: nothing is added to the list here.
/// </summary>
public static class ProjectFinder
{
    /// <summary>The folders that still exist and are not in <paramref name="projects"/>, the last used first.</summary>
    public static List<FoundProject> Find(IEnumerable<AppDefinition> defs, IReadOnlyList<string> projects, CancellationToken ct)
    {
        var ran = new List<(string Folder, string App, DateTime At)>();
        foreach (var def in defs.Where(UsageStats.Supports))
        {
            foreach (var log in LogReader.Find(def, projects, usage: true, int.MaxValue).Where(f => LogParsers.Find(f.Format) is { WholeFile: false } && ProjectUse.SessionPath(f.Path) == f.Path))
            {
                ct.ThrowIfCancellationRequested();
                if (SessionFolder.Of(log) is { Length: > 0 } folder)
                {
                    ran.Add((folder, def.Id, log.Modified));
                }
            }
        }

        var folders = ran.GroupBy(r => r.Folder.TrimEnd('/', '\\'), StringComparer.FromComparison(ProjectStore.Comparison)).Where(g => !projects.Any(p => ProjectStore.Same(p, g.Key)) && Path.IsPathRooted(g.Key) && Directory.Exists(g.Key)).ToList();
        var known = projects.Concat(folders.Select(g => g.Key)).ToList();
        return [.. folders.Select(g => new FoundProject(g.Key, [.. g.GroupBy(r => r.App).OrderByDescending(a => a.Count()).Select(a => a.Key)], g.Count(), g.Max(r => r.At),
                g.Count() == 1 || ProjectStore.Owner(g.Key, known.Where(k => !ProjectStore.Same(k, g.Key))) != null))
            .OrderByDescending(f => f.Last)];
    }
}
