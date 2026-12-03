// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>One row of the heatmap: a project (or the rest, <see cref="Project"/> null), its value on each day of the period, and the sum.</summary>
public record HeatRow(string? Project, string Name, double[] Values, double Total);

/// <summary>Cost (or tokens, when no model has a price) per project per day.</summary>
/// <param name="Money">The values are USD; false: tokens (input, output and cache writes).</param>
public record HeatMap(List<HeatRow> Rows, DateOnly First, bool Money, double Max)
{
    /// <summary>The cell's step from 0 (none) to <paramref name="steps"/>: the root of its share of the largest cell, so a small day still shows next to a big one.</summary>
    public int Level(double value, int steps) => value <= 0 || Max <= 0 ? 0 : Math.Clamp((int)Math.Ceiling(Math.Sqrt(value / Max) * steps), 1, steps);
}

/// <summary>Where the money went: <see cref="HeatMap"/> from usage buckets, and the sessions of a cell.</summary>
public static class UsageMap
{
    /// <summary>The name of a project folder, or "No project".</summary>
    public static string Name(string? project)
    {
        if (string.IsNullOrWhiteSpace(project))
        {
            return "No project";
        }

        // Both slash styles on every OS: a Windows path in a log read on Linux must still give its folder.
        var trimmed = project.TrimEnd('/', '\\');
        var name = trimmed[(trimmed.LastIndexOfAny(['/', '\\']) + 1)..];
        return name.Length > 0 ? name : project;
    }

    /// <param name="maxRows">Projects shown with a row of their own, the most spent first; the rest are summed in one "Other" row.</param>
    public static HeatMap Build(IEnumerable<UsageBucket> buckets, DateOnly first, DateOnly last, int maxRows)
    {
        var list = buckets.Where(b => b.Day >= first && b.Day <= last).ToList();
        var priced = list.Any(b => ModelCatalog.Cost(b) != null);
        var days = last.DayNumber - first.DayNumber + 1;
        double Value(UsageBucket b) => priced ? (double)(ModelCatalog.Cost(b) ?? 0) : b.Input + b.Output + b.CacheWrite;
        var perProject = list.GroupBy(b => b.Project).Select(g =>
        {
            var v = new double[days];
            foreach (var b in g)
            {
                v[b.Day.DayNumber - first.DayNumber] += Value(b);
            }

            return (Project: g.Key, Values: v, Total: v.Sum());
        }).Where(p => p.Total > 0).OrderByDescending(p => p.Total).ToList();

        List<HeatRow> rows = [.. perProject.Take(maxRows).Select(p => new HeatRow(p.Project, Name(p.Project), p.Values, p.Total))];
        if (perProject.Count > maxRows)
        {
            var rest = new double[days];
            foreach (var p in perProject.Skip(maxRows))
            {
                for (var i = 0; i < days; i++)
                {
                    rest[i] += p.Values[i];
                }
            }

            rows.Add(new(null, "Other", rest, rest.Sum()));
        }

        return new(rows, first, priced, rows.Count == 0 ? 0 : rows.Max(r => r.Values.Max()));
    }

    /// <summary>
    /// The sessions that had replies on <paramref name="day"/> in a project (<paramref name="shown"/> are the projects with a row of their own: for the "Other" row,
    /// <paramref name="project"/> null, every other project), the earliest first.
    /// </summary>
    public static List<SessionUse> SessionsOn(IEnumerable<SessionUse> sessions, DateOnly day, string? project, IReadOnlySet<string> shown) =>
        [.. sessions.Where(s => DateOnly.FromDateTime(s.Start) <= day && day <= DateOnly.FromDateTime(s.End) && (project == null ? !shown.Contains(s.Project) : s.Project == project))
            .OrderBy(s => s.Start)];
}
