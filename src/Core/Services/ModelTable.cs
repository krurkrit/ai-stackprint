// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>The model data in use: built-in or downloaded (the newer), with your changes. Not changed once built: changed files make a new table.</summary>
public sealed class ModelTable
{
    public Dictionary<string, ModelInfo> Models { get; init; } = new(StringComparer.OrdinalIgnoreCase);
    /// <summary>Date of the data (YYYY-MM-DD), from its <c>updated</c>.</summary>
    public string? Updated { get; init; }
    /// <summary>The downloaded copy is used (newer than the built-in one).</summary>
    public bool Downloaded { get; init; }

    private string? _tierKey;

    /// <summary>Every model's tier thresholds in one string: usage read with other thresholds is split differently, so it is read again.</summary>
    public string TierKey => _tierKey ??= string.Join(";", Models.Where(m => m.Value.Above is { Count: > 0 }).OrderBy(m => m.Key, StringComparer.Ordinal)
        .Select(m => m.Key + ":" + string.Join(",", m.Value.Above!.Select(t => t.Tokens))));
}
