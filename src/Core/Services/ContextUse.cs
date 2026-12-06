// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>How full an app's context limit is when a session starts in <paramref name="Start"/>: what loads at launch and counts, against the limit.</summary>
/// <param name="Unit">"bytes" or "characters", as the app counts.</param>
public sealed record ContextUse(string Project, string AppId, string Start, long Used, long Limit, string Unit)
{
    /// <summary>From this share of the limit a chain is near it: the warning color, and the default of the instructions alert.</summary>
    public const double NearShare = 0.8;

    public double Percent => Limit <= 0 ? 0 : 100.0 * Used / Limit;

    public ContextLevel Level => Of(Used, Limit);

    /// <summary>Under 80 % fine, from 80 % to the limit near, over the limit over.</summary>
    public static ContextLevel Of(long used, long limit) =>
        limit <= 0 ? ContextLevel.Fine : used > limit ? ContextLevel.Over : used >= limit * NearShare ? ContextLevel.Near : ContextLevel.Fine;
}
