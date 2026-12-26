// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>One log file read as one session: the project it mostly worked in, its first and last reply, tokens (as the Usage page counts them), replies, and the minutes it was in use.</summary>
/// <param name="Active">The time between replies, each gap counted up to <see cref="UsageHours.IdleAfter"/>: a session left open over a night or resumed days later is not days long.</param>
/// <param name="Models">The models it used, with a line break between.</param>
public record SessionSpan(string Project, DateTime Start, DateTime End, long Tokens, int Messages, double Active, string? Models = null);
