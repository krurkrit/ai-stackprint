// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Models;

/// <summary>A model seen for a provider (or not matched): where it was seen (logs, config files), its tokens and cost in the period.</summary>
public sealed record ProviderModel(string Name, IReadOnlyList<string> Where, long Tokens, decimal? Cost);
