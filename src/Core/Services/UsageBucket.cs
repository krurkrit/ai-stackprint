// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>Usage of one day, model and project (what is kept per file instead of every event).</summary>
/// <param name="Tier">The long-context tier its replies were over (the tier's <c>tokens</c>; 0 = base price), from the model data when the log was read.</param>
/// <param name="Effort">The effort level of its replies; null when the log does not say.</param>
/// <remarks>Split by everything that changes the price (tier, fast mode, US-only processing); prices are applied when shown, so a changed price needs no new read.</remarks>
public record UsageBucket(DateOnly Day, string Model, string Project, long Input, long Output, long CacheRead, long CacheWrite, long Reasoning, int Messages, int SubAgentMessages, decimal? Cost = null,
    long CacheWrite1h = 0, long Tier = 0, bool Fast = false, bool UsOnly = false, int WebSearches = 0, string? Effort = null);
