// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>The chart's points and the trend line through them (score = <see cref="Intercept"/> + <see cref="Slope"/> × log10 price); no line with fewer than 3 points.</summary>
public sealed record ValueMap(List<ValuePoint> Points, double Slope, double Intercept, bool HasLine)
{
    /// <summary>The score the trend line gives at a price.</summary>
    public double Fit(double price) => Intercept + (Slope * Math.Log10(price));
}
