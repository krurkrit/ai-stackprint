// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;

namespace AiStackprint.Services;

/// <param name="Area">Skills, Plugins or Projects.</param>
/// <param name="Subject">The skill, plugin, app or project it is about.</param>
public record HealthIssue(string Area, string Subject, string App, Finding Finding, Item? Item = null)
{
    /// <summary>The project folder, for issues of the Projects area.</summary>
    public string? Project { get; init; }
}
