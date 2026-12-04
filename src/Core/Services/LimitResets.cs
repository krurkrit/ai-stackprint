// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>A limit reset the provider has granted and nobody has used yet: used once, it empties the limit windows; at <paramref name="ExpiresAt"/> it is lost.</summary>
/// <param name="Title">What the provider calls it ("Full reset (Weekly + 5 hr)").</param>
public record LimitReset(DateTime ExpiresAt, DateTime? GrantedAt, string Title);
