// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <param name="Plan">The plan the provider or the local sign-in names (Pro, Max 20x, Plus…).</param>
/// <param name="Resets">The limit resets that can still be used, when the provider lists them; null when it does not or the list could not be read.</param>
public record LimitSnapshot(string? Plan, List<LimitWindow> Windows, DateTime FetchedAt, string? Note = null, bool FromLogs = false, IReadOnlyList<LimitReset>? Resets = null);
