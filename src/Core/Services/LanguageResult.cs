// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>What <see cref="LanguageUpdate"/> did.</summary>
/// <param name="Ok">False: nothing changed, and what was here stays.</param>
/// <param name="Error">Why not.</param>
/// <param name="ListRead">GitHub answered with the list, or that it has not changed.</param>
/// <param name="Etag">GitHub's ETag of the list, sent as If-None-Match next time.</param>
public sealed record LanguageResult(bool Ok, Phrase? Error, bool ListRead, string? Etag);
