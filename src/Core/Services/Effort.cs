// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>
/// The effort levels a model can be asked to work at, as the apps write them (<c>low</c> … <c>max</c>): their order and names. A level not known here (a
/// new one) keeps its own name and comes last.
/// </summary>
public static class Effort
{
    public const string NotRecorded = "Not recorded";

    /// <summary>The known levels, lowest first.</summary>
    public static readonly IReadOnlyList<string> Levels = ["low", "medium", "high", "xhigh", "max"];

    /// <summary>The level as an app wrote it, in one spelling; null when there is none.</summary>
    public static string? Clean(string raw) => raw.Trim().ToLowerInvariant() is { Length: > 0 and <= 20 } level ? level : null;

    /// <summary>0 for the lowest; the number of levels for one not known; one more for none, so it sorts last.</summary>
    public static int Rank(string? level) => level == null ? Levels.Count + 1 : Levels.ToList().IndexOf(level) is >= 0 and var i ? i : Levels.Count;

    /// <summary>"Extra high" for <c>xhigh</c>, "Not recorded" for none.</summary>
    public static string Name(string? level) => level switch
    {
        null => NotRecorded,
        "xhigh" => "Extra high",
        _ => char.ToUpperInvariant(level[0]) + level[1..]
    };

    /// <summary>The levels of a session's own replies in the order used, the same one after another once: one entry when it never changed. Sub-agents are left out: they can have a level of their own.</summary>
    internal static List<string> Steps(IEnumerable<UsageEvent> events)
    {
        var steps = new List<string>();
        foreach (var level in events.Where(e => !e.SubAgent).Select(e => e.Effort).OfType<string>())
        {
            if (steps.Count == 0 || steps[^1] != level)
            {
                steps.Add(level);
            }
        }

        return steps;
    }

    /// <summary>What was used at each level, lowest first, "Not recorded" last.</summary>
    public static List<EffortUse> Use(IEnumerable<UsageBucket> buckets) =>
        [.. buckets.GroupBy(b => b.Effort).OrderBy(g => Rank(g.Key)).ThenBy(g => g.Key, StringComparer.Ordinal)
            .Select(g => new EffortUse(g.Key, ProjectUse.TokensOf(g), g.Sum(b => b.Messages), g.Sum(b => b.Output), AppUsage.CostOf(g)))];
}
