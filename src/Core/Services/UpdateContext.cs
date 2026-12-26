// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;

namespace AiStackprint.Services;

/// <summary>What a source reads: the app definitions and the items of the scan, an HTTP client (tests answer from a function), and the home folder.</summary>
public sealed record UpdateContext(IReadOnlyList<AppDefinition> Defs, IReadOnlyList<Item> Items, HttpClient Http, string Home)
{
    /// <summary>The skills tool's lock file; null: this user's, read when needed.</summary>
    public SkillsLock? SkillsLock { get; init; }
}
