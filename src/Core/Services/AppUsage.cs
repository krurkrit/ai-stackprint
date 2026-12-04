// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;

namespace AiStackprint.Services;

/// <summary>One app's usage in the period.</summary>
public record AppUsage(AppDefinition App, UsageResult Result)
{
    /// <summary>Input, output and cache writes; cache reads apart (as the Usage card counts them).</summary>
    public long Tokens => Result.Buckets.Sum(b => b.Input + b.Output + b.CacheWrite);

    /// <summary>The app's own cost figures where its log has them, else an estimate from prices; null when no bucket has a price.</summary>
    public decimal? Cost => CostOf(Result.Buckets);

    public static decimal? CostOf(IEnumerable<UsageBucket> buckets)
    {
        decimal? total = null;
        foreach (var b in buckets)
        {
            if (ModelCatalog.Cost(b) is { } c)
            {
                total = (total ?? 0) + c;
            }
        }

        return total;
    }
}
