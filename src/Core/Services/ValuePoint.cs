// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>One run of a model on the score-against-cost chart: a model at one effort level.</summary>
/// <param name="Name">As Artificial Analysis names it, with the effort: "GPT-6 (High)".</param>
/// <param name="Model">The name without the effort; the runs of one model share it.</param>
/// <param name="Effort">"High", "Max", …; empty when the name says none.</param>
/// <param name="Key">The catalog key of the model, or null when the catalog has no such model.</param>
/// <param name="Cost">USD per task of the Intelligence Index.</param>
/// <param name="Score">The Artificial Analysis intelligence index.</param>
/// <param name="Gap">Points under the Pareto line at its cost; 0 on the line.</param>
/// <param name="Used">The model shows in your logs.</param>
public sealed record ValuePoint(string Name, string Model, string Effort, string Provider, string? Key, double Cost, double Score, double Gap, bool Used);
