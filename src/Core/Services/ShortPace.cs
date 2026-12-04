// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>
/// The short window (5-hour) inside the long one. <paramref name="Share"/>: how much of the long window one full short window is worth, in percent,
/// worked out from readings where both rose; null until there is enough to tell. <paramref name="FullAt"/>: when it fills at its pace so far, if before it resets.
/// </summary>
public record ShortPace(string Name, DateTime Start, DateTime End, double Used, double? Share, DateTime? FullAt)
{
    /// <summary>The pace line of the short window on the long window's scale: from its start to its end, rising by <see cref="Share"/>.</summary>
    public (double From, double To)? Line(double longUsed) => Share is { } s ? (longUsed - Used / 100 * s, longUsed - Used / 100 * s + s) : null;

    /// <summary>
    /// The long window's even pace on this window's scale (100 % = its quota), at its start and at its reset: the 5-hour view's weekly pace line.
    /// Above 0 at the start: the week was behind its even pace, and that much of this window is in hand; null until <see cref="Share"/> is known.
    /// </summary>
    public (double From, double To)? WeeklyLine(double longUsed, DateTime longStart, DateTime longEnd)
    {
        if (Share is not { } s || s <= 0 || longEnd <= longStart)
        {
            return null;
        }

        var atStart = longUsed - (Used / 100 * s);   // the week's use when this window started
        double Even(DateTime t) => 100 * (t - longStart) / (longEnd - longStart);
        return ((Even(Start) - atStart) / s * 100, (Even(End) - atStart) / s * 100);
    }
}
