// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <param name="Previous">The reading before <see cref="Data"/>, for the pace forecast.</param>
public record LimitStatus(LimitState State, LimitSnapshot? Data, LimitSnapshot? Previous, string? Message, bool Busy)
{
    /// <summary><see cref="Credential.Account"/> and the end of its token, in memory only.</summary>
    public string? Account { get; init; }
    public DateTime? SignInExpires { get; init; }
}
