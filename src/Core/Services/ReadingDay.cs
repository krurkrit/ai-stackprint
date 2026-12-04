// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>One day of an app's limit readings: the highest percent of any of its limits, and of each limit (highest first).</summary>
public sealed record ReadingDay(DateOnly Day, double High, IReadOnlyList<(string Window, double Percent)> Windows);
