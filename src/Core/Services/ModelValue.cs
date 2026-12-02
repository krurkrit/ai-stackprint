// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Globalization;

namespace AiStackprint.Services;

/// <summary>One model on the price-against-score chart.</summary>
/// <param name="Price">USD per 1M tokens, 3 input tokens to 1 output token (<see cref="ModelValue.Blend"/>).</param>
/// <param name="Score">The Artificial Analysis intelligence index of its best run.</param>
/// <param name="Gap">Points above (positive) or below the trend line at its price; 0 when there is no line.</param>
/// <param name="Used">The model shows in your logs.</param>
public sealed record ValuePoint(string Key, string Provider, double Price, double Score, double Gap, bool Used);

/// <summary>The chart's points and the trend line through them (score = <see cref="Intercept"/> + <see cref="Slope"/> × log10 price); no line with fewer than 3 points.</summary>
public sealed record ValueMap(List<ValuePoint> Points, double Slope, double Intercept, bool HasLine)
{
    /// <summary>The score the trend line gives at a price.</summary>
    public double Fit(double price) => Intercept + (Slope * Math.Log10(price));
}

/// <summary>Price against score: which models give more score than their price predicts. A line through all models (least squares on log price), the gap of each from it.</summary>
public static class ModelValue
{
    /// <summary>The price of a typical call: three input tokens for each output token.</summary>
    public static double Blend(double input, double output) => ((3 * input) + output) / 4;

    /// <param name="rows">The catalog with your changes (their prices count).</param>
    /// <param name="benchmarks">The saved Artificial Analysis rows.</param>
    /// <param name="used">Catalog keys of the models in your logs.</param>
    public static ValueMap Build(IReadOnlyList<ModelRow> rows, IReadOnlyList<Benchmark> benchmarks, IReadOnlySet<string> used)
    {
        var keys = rows.Select(r => r.Key).ToList();
        var raw = new List<(ModelRow Row, double Price, double Score)>();
        foreach (var r in rows)
        {
            if (Number(r, "price.input") is not { } input || Number(r, "price.output") is not { } output)
            {
                continue;
            }

            var price = Blend(input, output);
            if (price > 0 && BenchmarkStore.Best(r.Key, keys, benchmarks) is { Intelligence: { } score })
            {
                raw.Add((r, price, score));
            }
        }

        var hasLine = raw.Count >= 3 && raw.Select(p => Math.Log10(p.Price)).Distinct().Count() > 1;
        double slope = 0, intercept = 0;
        if (hasLine)
        {
            double mx = raw.Average(p => Math.Log10(p.Price)), my = raw.Average(p => p.Score);
            slope = raw.Sum(p => (Math.Log10(p.Price) - mx) * (p.Score - my)) / raw.Sum(p => Math.Pow(Math.Log10(p.Price) - mx, 2));
            intercept = my - (slope * mx);
        }

        var points = raw.Select(p => new ValuePoint(p.Row.Key, p.Row.Provider, p.Price, p.Score, hasLine ? p.Score - (intercept + (slope * Math.Log10(p.Price))) : 0, used.Contains(p.Row.Key))).ToList();
        return new(points, slope, intercept, hasLine);
    }

    /// <summary>The points furthest above the line, best first (none without a line).</summary>
    public static List<ValuePoint> Best(ValueMap map, int count) => map.HasLine ? [.. map.Points.Where(p => p.Gap > 0).OrderByDescending(p => p.Gap).Take(count)] : [];

    private static double? Number(ModelRow r, string field) =>
        r.Values.TryGetValue(field, out var v) && double.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out var d) && d >= 0 ? d : null;
}
