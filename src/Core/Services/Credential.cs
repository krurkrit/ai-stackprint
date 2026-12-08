// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>A saved sign-in found on this computer. <see cref="File"/> is watched: a new sign-in there clears "sign in again".</summary>
public record Credential(string Token, DateTime? Expires, string File, string? Plan, IReadOnlyDictionary<string, string>? Extra = null)
{
    /// <summary>The signed-in account (its email), to show only: never saved, logged or exported.</summary>
    public string? Account { get; init; }
}
