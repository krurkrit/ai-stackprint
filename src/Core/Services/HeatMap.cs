// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>Cost (or tokens, when no model has a price) per project per day.</summary>
/// <param name="Money">The values are USD; false: tokens (input, output and cache writes).</param>
public record HeatMap(List<HeatRow> Rows, DateOnly First, bool Money, double Max)
{
    /// <summary>The cell's step from 0 (none) to <paramref name="steps"/>: the root of its share of the largest cell, so a small day still shows next to a big one.</summary>
    public int Level(double value, int steps) => value <= 0 || Max <= 0 ? 0 : Math.Clamp((int)Math.Ceiling(Math.Sqrt(value / Max) * steps), 1, steps);
}
