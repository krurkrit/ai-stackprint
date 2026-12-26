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

    private static int Rank(string kind) => Array.IndexOf(Kinds, kind) is var i and >= 0 ? i : Kinds.Length;
}
