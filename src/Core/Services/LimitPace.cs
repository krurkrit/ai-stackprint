// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>
/// Pace of the longest limit window (weekly): how much is used against an even pace that reaches 100 % at the reset, the forecast at the recent pace,
/// and the short window inside it.
/// </summary>
public record LimitPace(string Name, DateTime Start, DateTime End, DateTime Now, double Used, List<PacePoint> Points, double PerHour, DateTime? FullAt, double LeftAtReset, ShortPace? Short)
{
    /// <summary>Where an even pace would be now (0–100).</summary>
    public double PaceNow => Math.Clamp((Now - Start) / (End - Start) * 100, 0, 100);

    /// <summary>Percent per day that uses the rest exactly by the reset.</summary>
    public double PerDayToLast => Math.Max(0, 100 - Used) / Math.Max((End - Now).TotalDays, 1 / 24.0);
}
