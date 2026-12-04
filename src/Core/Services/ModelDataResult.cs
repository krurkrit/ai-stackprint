// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>What a model data check did.</summary>
/// <param name="Saved">A new copy was saved to cache/models.json.</param>
/// <param name="Ok">GitHub answered with usable data or "not changed"; false: the last good copy stays and the check is tried again later.</param>
/// <param name="Message">For Settings, e.g. "New model data from 2026-11-22." or "GitHub answered 403 (rate limit)."</param>
/// <param name="Etag">GitHub's ETag of the saved copy, sent as If-None-Match next time.</param>
public sealed record ModelDataResult(bool Saved, bool Ok, string Message, string? Etag);
