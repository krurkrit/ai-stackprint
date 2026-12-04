// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>Tokens (input + output + cache write; cache reads apart), messages and estimated cost for a time window.</summary>
public record WindowUse(long Tokens, long CacheRead, int Messages, decimal? Cost);
