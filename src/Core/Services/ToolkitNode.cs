// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>One node of the chart: an app on the left (<see cref="Id"/> null for the folded rest), a kind in the middle or a level on the right (<see cref="Id"/> is its key).</summary>
/// <param name="Folded">For "Others": how many apps it holds.</param>
public record ToolkitNode(string? Id, string Name, int Count, int Folded = 0);
