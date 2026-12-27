// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <param name="Sessions">Files with usage in the period.</param>
/// <param name="Files">Log files that have a usage parser.</param>
/// <param name="Capped">Some file was longer than the part that is read.</param>
/// <param name="Edits">Lines changed: lines the agent added and removed per day, project, file and session (from logs still on disk only, not the archive).</param>
/// <param name="Uses">What was used, only in an imported archive (<see cref="ItemUseReader"/> reads the logs for it).</param>
/// <param name="Archived">Days whose rows come from the <see cref="UsageArchive"/> (the tool deleted its logs of them), or null.</param>
public record UsageResult(List<UsageBucket> Buckets, int Sessions, int Files, bool Capped, UsageLive? Live = null, List<HourUse>? Hours = null, List<SessionUse>? Spans = null, IReadOnlySet<DateOnly>? Archived = null,
    List<LineEdit>? Edits = null, List<ItemUse>? Uses = null);
