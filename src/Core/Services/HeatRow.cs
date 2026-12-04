// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>One row of the heatmap: a project (or the rest, <see cref="Project"/> null), its value on each day of the period, and the sum.</summary>
public record HeatRow(string? Project, string Name, double[] Values, double Total);
