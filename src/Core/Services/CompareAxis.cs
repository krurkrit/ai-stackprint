// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>One axis of the Models comparison: the model field it reads and whether a bigger value is better (sizes) or a smaller one (prices).</summary>
public sealed record CompareAxis(string Label, string Field, bool HigherIsBetter);
