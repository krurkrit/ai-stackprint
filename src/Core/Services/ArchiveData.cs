// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>What the archive holds for one app: usage buckets, tokens per hour and sessions, each of the days it keeps.</summary>
public sealed record ArchiveData(List<UsageBucket> Buckets, List<HourUse> Hours, List<SessionUse> Spans)
{
    public static ArchiveData Empty => new([], [], []);
}
