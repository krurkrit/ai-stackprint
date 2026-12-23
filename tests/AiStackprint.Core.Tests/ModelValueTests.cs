// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

using Xunit;

namespace AiStackprint.Core.Tests;

public sealed class ModelValueTests
{
    private static ModelRow Row(string key, string provider, string? input, string? output) =>
        new(key, provider, new Dictionary<string, string?> { ["price.input"] = input, ["price.output"] = output }.Where(p => p.Value != null).ToDictionary(p => p.Key, p => p.Value!),
            new Dictionary<string, string>(), new HashSet<string>(), false);

    private static Benchmark Bench(string slug, double? intelligence, double? cost, string? name = null) => new(slug, name ?? slug, "Google", intelligence, null, null, null, null, null, null, cost);

    [Fact]
    public void The_Pareto_line_holds_the_runs_that_nothing_as_cheap_beats()
    {
        List<Benchmark> bench = [Bench("cheap", 40, 1), Bench("under", 30, 2), Bench("tie", 40, 3), Bench("top", 60, 10), Bench("dear", 50, 20)];

        var map = ModelValue.Build([], bench, new HashSet<string>());

        Assert.Equal(["cheap", "top"], map.Front.Select(p => p.Name));
        Assert.Equal(10, map.Points.Single(p => p.Name == "under").Gap);
        Assert.Equal(10, map.Points.Single(p => p.Name == "dear").Gap);
    }

    [Fact]
    public void Runs_without_a_score_or_a_cost_are_left_out()
    {
        List<Benchmark> bench = [Bench("a", 55, 1), Bench("no-cost", 70, null), Bench("no-score", null, 1), Bench("free", 30, 0)];

        Assert.Equal(["a"], ModelValue.Build([], bench, new HashSet<string>()).Points.Select(p => p.Name));
    }

    [Fact]
    public void Runs_of_one_model_are_joined_and_catalog_models_are_marked()
    {
        List<ModelRow> rows = [Row("gpt-6", "openai", "2", "6")];
        List<Benchmark> bench = [Bench("gpt-6-high", 65, 5, "GPT-6 (High)"), Bench("gpt-6-low", 50, 1, "GPT-6 (Low, Default Fallback)"), Bench("other", 40, 2, "Other")];

        var map = ModelValue.Build(rows, bench, new HashSet<string> { "gpt-6" });

        Assert.Equal(["Low", "High"], map.Runs("GPT-6").Select(p => p.Effort));
        Assert.Equal(["GPT-6 (High)", "Other"], map.BestRuns().Order(StringComparer.Ordinal));
        Assert.All(map.Runs("GPT-6"), p => Assert.Equal(("gpt-6", "openai", true), (p.Key!, p.Provider, p.Used)));
        var other = map.Points.Single(p => p.Name == "Other");
        Assert.Null(other.Key);
        Assert.Equal("gemini", other.Provider);   // from the creator, Google
    }
}
