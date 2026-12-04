// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>One model of default/models.json, with your changes from ~/.ai-stackprint/models.json on top.</summary>
public sealed class ModelInfo
{
    public string Provider { get; set; } = "custom";
    public long? ContextWindow { get; set; }
    public long? MaxOutput { get; set; }
    public ModelPrice? Price { get; set; }
    public List<PriceTier>? Above { get; set; }
    /// <summary>fast (fast mode), us (US-only processing).</summary>
    public Dictionary<string, decimal>? Multipliers { get; set; }
    /// <summary>USD per web search.</summary>
    public decimal? WebSearch { get; set; }
    public string? Retires { get; set; }
    public string? Successor { get; set; }
    public string? RetiresSource { get; set; }
    public string? Source { get; set; }
}
