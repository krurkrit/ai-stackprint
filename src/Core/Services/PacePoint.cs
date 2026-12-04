// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>A point of the usage line; <paramref name="Measured"/> is false for the reset (0 % by definition) before the first reading.</summary>
public record PacePoint(DateTime At, double Used, bool Measured = true);
