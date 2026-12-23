// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>The chart's points, cheapest first.</summary>
public sealed record ValueMap(List<ValuePoint> Points)
{
    /// <summary>The Pareto line: the runs that nothing as cheap or cheaper beats on score, cheapest first.</summary>
    public List<ValuePoint> Front => [.. Points.Where(p => p.Gap <= 0)];

    /// <summary>The highest-scoring run of every model: what the chart shows until you pick.</summary>
    public HashSet<string> BestRuns() => [.. Points.GroupBy(p => p.Model).Select(g => g.MaxBy(p => p.Score)!.Name)];

    /// <summary>The runs of one model, cheapest first.</summary>
    public List<ValuePoint> Runs(string model) => [.. Points.Where(p => p.Model == model)];
}
