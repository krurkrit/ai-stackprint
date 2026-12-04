// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <param name="Effect">allow, ask or deny.</param>
/// <param name="Note">Why it has no effect, or where else it is set; null when nothing to say.</param>
public record ClaudeRule(string Effect, string Rule, string Level, string File, string? Note);
