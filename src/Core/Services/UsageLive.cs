// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <param name="Limits">Latest reading per window, from the newest logs (empty for apps that do not log limits).</param>
/// <param name="Block">The current 5-hour block (starts at the first message after a 5-hour gap, on the hour); null when none is active.</param>
public record UsageLive(List<LimitSample> Limits, WindowUse Last5h, WindowUse Last7d, DateTime? BlockStart, WindowUse? Block);
