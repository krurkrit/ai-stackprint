// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>What a benchmark download did. <see cref="Message"/> never contains the key.</summary>
public sealed record BenchmarkResult(bool Ok, string Message, int Count);
