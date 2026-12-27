// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;

namespace AiStackprint.Services;

/// <param name="Area">Skills, Plugins, Projects, Safety, Config files, Models, Hooks or MCP servers.</param>
/// <param name="Subject">The skill, plugin, app or project it is about.</param>
public record HealthIssue(string Area, string Subject, string App, Finding Finding, Item? Item = null)
{
    /// <summary>The project folder, for issues of the Projects area.</summary>
    public string? Project { get; init; }

    /// <summary>A change the row offers as a button, by name (the page knows what each does and asks first): <see cref="CleanupPeriod.Fix"/> and those of <see cref="UseFindings"/>. Null for most rows.</summary>
    public string? Fix { get; init; }

    /// <summary>The hook, for issues of the Hooks area.</summary>
    public Hook? Hook { get; init; }

    /// <summary>The skills or plugins one row stands for (<see cref="UseFindings.Review"/>, <see cref="UseFindings.ReviewPlugins"/>).</summary>
    public IReadOnlyList<Item> Items { get; init; } = [];

    /// <summary>The servers one row stands for (<see cref="UseFindings.ReviewServers"/>).</summary>
    public IReadOnlyList<McpServer> Servers { get; init; } = [];
}
