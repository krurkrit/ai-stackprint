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

    private static Benchmark Bench(string slug, double? intelligence) => new(slug, slug, "", intelligence, null, null, null, null, null, null, null);

    [Fact]
    public void The_price_is_three_input_tokens_to_one_output_token()
    {
        Assert.Equal(6.0, ModelValue.Blend(4, 12));   // (3 × 4 + 12) / 4 = 6
    }

    [Fact]
    public void A_line_runs_through_the_models_and_the_gap_is_the_distance_above_it()
    {
        // score = 40 + 10 × log10(price), except "bargain" which is 8 points above it
        List<ModelRow> rows = [Row("a", "x", "1", "1"), Row("b", "x", "10", "10"), Row("c", "y", "100", "100"), Row("bargain", "y", "10", "10")];
        List<Benchmark> bench = [Bench("a", 40), Bench("b", 50), Bench("c", 60), Bench("bargain", 58)];

        var map = ModelValue.Build(rows, bench, new HashSet<string> { "b" });

        Assert.True(map.HasLine);
        Assert.Equal(4, map.Points.Count);
        var bargain = map.Points.Single(p => p.Key == "bargain");
        Assert.True(bargain.Gap > 0);
        Assert.Equal(58, map.Fit(10) + bargain.Gap, 6);   // gap = score - the line at its price
        Assert.Equal(["bargain"], ModelValue.Best(map, 5).Select(p => p.Key));   // the only one above the line
        Assert.True(map.Points.Single(p => p.Key == "b").Used);
        Assert.False(map.Points.Single(p => p.Key == "a").Used);
        Assert.Equal(0, map.Points.Sum(p => p.Gap), 6);   // a least-squares line leaves the gaps summing to zero
    }

    [Fact]
    public void Models_without_a_price_or_a_score_are_left_out_and_two_points_make_no_line()
    {
        List<ModelRow> rows = [Row("priced", "x", "2", "8"), Row("free", "x", "0", "0"), Row("no-price", "x", null, null), Row("no-score", "x", "1", "1"), Row("other", "y", "5", "5")];
        List<Benchmark> bench = [Bench("priced", 55), Bench("free", 30), Bench("no-price", 40), Bench("other", 60), Bench("no-score", null)];

        var map = ModelValue.Build(rows, bench, new HashSet<string>());

        Assert.Equal(["priced", "other"], map.Points.Select(p => p.Key));
        Assert.False(map.HasLine);
        Assert.All(map.Points, p => Assert.Equal(0, p.Gap));
        Assert.Empty(ModelValue.Best(map, 5));
    }

    [Fact]
    public void A_model_run_at_several_efforts_counts_with_its_best_run()
    {
        List<ModelRow> rows = [Row("gpt-6", "openai", "2", "6"), Row("gpt-6-mini", "openai", "1", "2"), Row("x", "z", "10", "10")];
        List<Benchmark> bench = [Bench("gpt-6-low", 50), Bench("gpt-6-high", 65), Bench("gpt-6-mini-high", 45), Bench("x", 70)];

        var map = ModelValue.Build(rows, bench, new HashSet<string>());

        Assert.Equal(65, map.Points.Single(p => p.Key == "gpt-6").Score);
        Assert.Equal(45, map.Points.Single(p => p.Key == "gpt-6-mini").Score);   // "gpt-6-mini-high" is not counted for "gpt-6"
    }
}
