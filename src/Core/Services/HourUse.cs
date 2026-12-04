// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>Tokens (input, output and cache writes, as the Usage page counts them) of one local hour of one day.</summary>
public record HourUse(DateOnly Day, int Hour, long Tokens);
