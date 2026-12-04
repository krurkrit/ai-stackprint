// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>An app's readings over a period, by day; <paramref name="Readings"/>: how many readings they come from.</summary>
public sealed record ReadingDays(IReadOnlyList<ReadingDay> Days, int Readings);
