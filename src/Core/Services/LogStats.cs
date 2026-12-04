// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;

namespace AiStackprint.Services;

/// <summary>Totals for one app's logs over a period. Session fields stay 0 for apps without a session parser.</summary>
public record LogStats(int Files, long Bytes, DateTime? Newest, DateTime? Oldest, List<LogFile> Largest,
    int Errors, int Warnings, bool TextCapped,
    int Sessions, int Prompts, int ToolCalls, int SubAgentSteps, long InputTokens, long OutputTokens,
    List<(string Tool, int Count)> TopTools, List<string> Models);
