// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Models;

/// <summary>Allowed values of a size or weight: <c>min</c>/<c>max</c>/<c>step</c>, or a list of <c>options</c>. Empty parts use the role's limits, then the built-in ones.</summary>
public sealed class FontLimit
{
    public double? Min { get; set; }
    public double? Max { get; set; }
    public double? Step { get; set; }
    public double[]? Options { get; set; }
}
