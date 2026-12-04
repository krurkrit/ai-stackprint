// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>What a plugin or extension says about itself, from whichever manifest it has.</summary>
public sealed record PluginManifest(string Description, string? Author, IReadOnlyList<string> Keywords, IReadOnlyList<string> Provides, string? Name = null, string? Version = null, string? File = null);
