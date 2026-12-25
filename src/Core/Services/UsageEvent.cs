// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>One billed model response. Input excludes cached tokens; cache read/write are separate. Reasoning is informational (already inside Output). Cost: USD the app itself recorded, null when it did not.</summary>
/// <param name="CacheWrite1h">The part of <paramref name="CacheWrite"/> written to the 1-hour cache (Anthropic); the rest is the short cache.</param>
/// <param name="Fast">Fast mode (Claude <c>speed: fast</c>); <paramref name="UsOnly"/>: US-only processing. Both multiply the price.</param>
/// <param name="Effort">The effort level the model worked at (<see cref="Services.Effort"/>); null when the log does not say.</param>
/// <param name="WebSearches">Web searches the model ran for this reply (priced per search).</param>
public record UsageEvent(DateTime Time, string Model, string Project, long Input, long Output, long CacheRead, long CacheWrite, long Reasoning, bool SubAgent, decimal? Cost = null,
    long CacheWrite1h = 0, bool Fast = false, bool UsOnly = false, int WebSearches = 0, string? Effort = null)
{
    /// <summary>The request's input size, which picks a long-context price tier: input + cache read + cache write.</summary>
    public long RequestInput => Input + CacheRead + CacheWrite;
}
