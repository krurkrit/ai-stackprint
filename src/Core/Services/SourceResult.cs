// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>What the last check of one source found.</summary>
/// <param name="Ok">false: the source could not be read this time; <paramref name="Items"/> are from the last time it worked.</param>
/// <param name="Message">For Settings: "3 updates", or why it failed.</param>
public sealed record SourceResult(DateTime CheckedUtc, bool Ok, string Message, List<UpdateItem> Items);
