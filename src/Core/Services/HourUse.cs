// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>Tokens (input, output and cache writes, as the Usage page counts them) of one local hour of one day.</summary>
/// <param name="Model">The model as the log names it; null for days archived before this was kept.</param>
public record HourUse(DateOnly Day, int Hour, long Tokens, string? Model = null);
