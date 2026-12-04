// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;

namespace AiStackprint.Services;

/// <summary>The plugin a row came from: its app, level, project and id (name@marketplace or the manifest's name).</summary>
public sealed record PluginOwner(AppDefinition App, string Level, string? Project, string Id)
{
    /// <summary>The Source shown for the plugin's rows: "Claude Code · name".</summary>
    public string Source => $"{App.Name} · {Id.Split('@')[0]}";
}
