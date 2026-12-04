// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>One reading of a usage limit written by the app: percent of the window used, and when the window resets.</summary>
public record LimitSample(DateTime Time, string Name, double UsedPercent, int WindowMinutes, DateTime ResetsAt);
