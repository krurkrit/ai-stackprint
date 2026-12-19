// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>
/// What the Dashboard's Updates card says about an <see cref="UpdateReport"/>: each thing once (<see cref="UpdateReport.Each"/>), apps first, then plugins, then
/// skills. A skill from a plugin is not in the report: it counts with its plugin.
/// </summary>
public static class UpdateSummary
{
    /// <summary>The kinds in the order they are shown.</summary>
    public static readonly string[] Kinds = ["App", "Plugin", "Skill"];

    /// <summary>The things with <paramref name="status"/>: apps first, then plugins, then skills, each kind by name.</summary>
    public static List<UpdateItem> Of(UpdateReport report, string status) =>
        [.. report.Each(status).OrderBy(i => Rank(i.Kind)).ThenBy(i => i.Name, StringComparer.OrdinalIgnoreCase)];

    /// <summary>How many of each kind, in <see cref="Kinds"/> order; a kind with none is left out.</summary>
    public static List<(string Kind, int Count)> ByKind(IEnumerable<UpdateItem> items)
    {
        var list = items.ToList();
        return [.. Kinds.Select(k => (k, list.Count(i => i.Kind == k))).Where(t => t.Item2 > 0)];
    }

    /// <summary>"… and 2 more plugins" or "… and 3 more: 2 plugins, 1 skill" for the items past the first <paramref name="shown"/>; null when none are left.</summary>
    public static string? More(IReadOnlyList<UpdateItem> items, int shown)
    {
        var rest = ByKind(items.Skip(shown));
        return rest.Count switch
        {
            0 => null,
            1 => $"… and {rest[0].Count} more {Noun(rest[0].Kind, rest[0].Count)}",
            _ => $"… and {rest.Sum(r => r.Count)} more: {string.Join(", ", rest.Select(r => Count(r.Kind, r.Count)))}"
        };
    }

    /// <summary>"2 plugins cannot be checked." or "3 cannot be checked: 2 plugins, 1 skill."; null when everything can be.</summary>
    public static string? CannotCheck(IReadOnlyList<UpdateItem> unknown)
    {
        var kinds = ByKind(unknown);
        return kinds.Count switch
        {
            0 => null,
            1 => $"{Count(kinds[0].Kind, kinds[0].Count)} cannot be checked.",
            _ => $"{kinds.Sum(k => k.Count)} cannot be checked: {string.Join(", ", kinds.Select(k => Count(k.Kind, k.Count)))}."
        };
    }

    /// <summary>Why each one cannot be checked, a line each ("pdf-tools@mk (plugin): …"); past <paramref name="max"/> lines, how many more.</summary>
    public static string Why(IReadOnlyList<UpdateItem> unknown, int max = 10)
    {
        var lines = unknown.Take(max).Select(i => $"{i.Name} ({Noun(i.Kind, 1)}): {i.Why ?? "no reason given"}").ToList();
        if (unknown.Count > max)
        {
            lines.Add($"… and {unknown.Count - max} more");
        }

        return string.Join("\n", lines);
    }

    /// <summary>"1 plugin", "2 plugins".</summary>
    public static string Count(string kind, int n) => $"{n} {Noun(kind, n)}";

    /// <summary>"app", "plugins".</summary>
    public static string Noun(string kind, int n) => kind.ToLowerInvariant() + (n == 1 ? "" : "s");

    private static int Rank(string kind) => Array.IndexOf(Kinds, kind) is var i and >= 0 ? i : Kinds.Length;
}
