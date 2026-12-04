// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;

namespace AiStackprint.Services;

/// <summary>The app, level and project the plugins found belong to, and the source entry that named the path (null for pluginManifest).</summary>
public sealed record PluginContext(AppDefinition App, string Level, string? Project, PluginSource? Source);
