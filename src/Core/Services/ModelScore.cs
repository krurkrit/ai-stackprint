// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>One model on the radar: a percent (0 to 100) and the raw value for each axis; a raw value of null means the data has none (shown as 0 %).</summary>
public sealed record ModelScore(string Key, IReadOnlyList<double> Percent, IReadOnlyList<double?> Raw);
