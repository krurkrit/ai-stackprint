// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <param name="UsedPercent">0–100.</param>
public record LimitWindow(string Name, double UsedPercent, DateTime? ResetsAt);
