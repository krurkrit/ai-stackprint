// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>Lines changed (Usage page, a project's page, the log viewer): totals of <see cref="LineEdit"/> rows by kind, day, project and session.</summary>
public static class LinesChanged
{
    /// <summary>Only the files of the ticked kinds (<see cref="LineCount.Kinds"/>).</summary>
    public static List<LineEdit> Of(IEnumerable<LineEdit> edits, IReadOnlySet<string> kinds) => [.. edits.Where(e => kinds.Contains(LineCount.KindOf(e.File)))];

    public static LineTotal Sum(IEnumerable<LineEdit> edits)
    {
        var list = edits as IReadOnlyCollection<LineEdit> ?? [.. edits];
        return new(list.Sum(e => e.Added), list.Sum(e => e.Removed), list.Select(e => e.File).Distinct(StringComparer.OrdinalIgnoreCase).Count());
    }

    /// <summary>Each kind's total, in the Kind menu's order.</summary>
    public static List<(string Kind, LineTotal Total)> ByKind(IEnumerable<LineEdit> edits)
    {
        var groups = edits.GroupBy(e => LineCount.KindOf(e.File)).ToDictionary(g => g.Key, g => g.ToList());
        return [.. LineCount.Kinds.Select(k => (k, Sum(groups.GetValueOrDefault(k) ?? [])))];
    }

    /// <summary>Each day from <paramref name="first"/> to <paramref name="last"/>, with 0 on a day without edits.</summary>
    public static List<(DateOnly Day, int Added, int Removed)> ByDay(IEnumerable<LineEdit> edits, DateOnly first, DateOnly last)
    {
        var days = edits.GroupBy(e => e.Day).ToDictionary(g => g.Key, g => (g.Sum(e => e.Added), g.Sum(e => e.Removed)));
        var res = new List<(DateOnly, int, int)>();
        for (var d = first; d <= last; d = d.AddDays(1))
        {
            var (a, r) = days.GetValueOrDefault(d);
            res.Add((d, a, r));
        }
        return res;
    }

    /// <summary>Projects, most lines added first.</summary>
    public static List<(string Project, LineTotal Total)> ByProject(IEnumerable<LineEdit> edits) =>
        [.. edits.GroupBy(e => e.Project, StringComparer.OrdinalIgnoreCase).Select(g => (g.Key, Sum(g))).OrderByDescending(p => p.Item2.Added).ThenBy(p => p.Key, StringComparer.OrdinalIgnoreCase)];

    /// <summary>Sessions (log files), most lines added first.</summary>
    public static List<(string Session, string Project, LineTotal Total)> BySession(IEnumerable<LineEdit> edits) =>
        [.. edits.GroupBy(e => e.Session, StringComparer.OrdinalIgnoreCase).Select(g => (g.Key, g.First().Project, Sum(g))).OrderByDescending(s => s.Item3.Added)];

    /// <summary>Files, most lines changed first.</summary>
    public static List<(string File, LineTotal Total)> ByFile(IEnumerable<LineEdit> edits) =>
        [.. edits.GroupBy(e => e.File, StringComparer.OrdinalIgnoreCase).Select(g => (g.Key, Sum(g))).OrderByDescending(f => f.Item2.Added + f.Item2.Removed)];

    /// <summary>Cost per 100 lines added; null without a cost or without added lines.</summary>
    public static decimal? PerHundredAdded(decimal? cost, int added) => cost is { } c && added > 0 ? c * 100 / added : null;
}
