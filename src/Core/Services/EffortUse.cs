// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>What was used at one effort level.</summary>
/// <param name="Level">As the app wrote it; null when its log does not say.</param>
/// <param name="Tokens">Input, output and cache writes.</param>
public sealed record EffortUse(string? Level, long Tokens, int Replies, long Output, decimal? Cost)
{
    public decimal? CostPerReply => Replies > 0 ? Cost / Replies : null;
}
