// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>Lines changed: lines added, lines removed and files touched (distinct paths).</summary>
public sealed record LineTotal(int Added, int Removed, int Files);
