// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Models;

/// <summary>Models › Providers: the providers in use, most tokens first, and the model names no provider was found for.</summary>
public sealed record ProviderMap(IReadOnlyList<ProviderGroup> Groups, IReadOnlyList<ProviderModel> NotMatched);
