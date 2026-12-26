// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

namespace AiStackprint.Models;

/// <summary>One provider on Models › Providers: the apps that use it and the models seen, with their tokens and cost in the period.</summary>
public sealed record ProviderGroup(string Id, Phrase Name, IReadOnlyList<ProviderApp> Apps, IReadOnlyList<ProviderModel> Models)
{
    public long Tokens => Models.Sum(m => m.Tokens);

    /// <summary>The cost of the models that have one; null when none has.</summary>
    public decimal? Cost => Models.Any(m => m.Cost != null) ? Models.Sum(m => m.Cost ?? 0) : null;
}
