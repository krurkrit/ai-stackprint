// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Models;

/// <summary>The look of a font setting after its links and offsets are worked out and fitted to its own limits.</summary>
public readonly record struct ResolvedFont(string Family, double Size, int Weight, double RawSize, double RawWeight);
