// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>One model on the price-against-score chart.</summary>
/// <param name="Price">USD per 1M tokens, 3 input tokens to 1 output token (<see cref="ModelValue.Blend"/>).</param>
/// <param name="Score">The Artificial Analysis intelligence index of its best run.</param>
/// <param name="Gap">Points above (positive) or below the trend line at its price; 0 when there is no line.</param>
/// <param name="Used">The model shows in your logs.</param>
public sealed record ValuePoint(string Key, string Provider, double Price, double Score, double Gap, bool Used);
