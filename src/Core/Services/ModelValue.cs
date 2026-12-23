// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>Score against cost per task: which runs give the most score for their cost (the Pareto line), and how far under it the others are.</summary>
public static class ModelValue
{
    /// <param name="rows">The catalog with your changes: it names the models that are yours and their providers.</param>
    /// <param name="benchmarks">The saved Artificial Analysis rows; those without a score or a cost per task are left out.</param>
    /// <param name="used">Catalog keys of the models in your logs.</param>
    public static ValueMap Build(IReadOnlyList<ModelRow> rows, IReadOnlyList<Benchmark> benchmarks, IReadOnlySet<string> used)
    {
        var keys = rows.Select(r => r.Key).ToList();
        var catalog = new Dictionary<string, ModelRow>();
        foreach (var r in rows)
        {
            foreach (var b in BenchmarkStore.Variants(r.Key, keys, benchmarks))
            {
                catalog.TryAdd(b.Slug, r);
            }
        }

        var points = new List<ValuePoint>();
        var best = double.MinValue;
        foreach (var b in benchmarks.Where(b => b is { Intelligence: not null, CostPerTask: > 0 }).OrderBy(b => b.CostPerTask).ThenByDescending(b => b.Intelligence))
        {
            var score = b.Intelligence!.Value;
            var (model, effort) = Split(b.Name);
            var row = catalog.GetValueOrDefault(b.Slug);
            var gap = score > best ? 0 : Math.Max(best - score, double.Epsilon);   // the same score for more money is not on the line

            best = Math.Max(best, score);
            points.Add(new(b.Name, model, effort, row?.Provider ?? Provider(b.Creator), row?.Key, b.CostPerTask!.Value, score, gap, row != null && used.Contains(row.Key)));
        }

        return new(points);
    }

    /// <summary>"GPT-6 (High, Default Fallback)" is the model "GPT-6" at the effort "High".</summary>
    internal static (string Model, string Effort) Split(string name)
    {
        var open = name.LastIndexOf(" (", StringComparison.Ordinal);
        return open > 0 && name.EndsWith(')') ? (name[..open], name[(open + 2)..^1].Split(',')[0]) : (name, "");
    }

    /// <summary>The catalog's provider key for a creator name.</summary>
    private static string Provider(string creator) => creator.ToLowerInvariant() switch
    {
        "google" => "gemini",
        "spacexai" => "xai",
        var c => c
    };
}
