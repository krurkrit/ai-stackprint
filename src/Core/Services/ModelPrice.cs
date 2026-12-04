// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>USD per 1M tokens. A missing value is unknown, not free (default/models.schema.json).</summary>
public class ModelPrice
{
    public decimal? Input { get; set; }
    public decimal? Output { get; set; }
    public decimal? CacheRead { get; set; }
    /// <summary>Short cache (Anthropic: 5 minutes).</summary>
    public decimal? CacheWrite { get; set; }
    /// <summary>Anthropic 1-hour cache.</summary>
    public decimal? CacheWrite1h { get; set; }

    /// <summary>Input and output are known: enough for a cost.</summary>
    public bool Known => Input != null && Output != null;
}
