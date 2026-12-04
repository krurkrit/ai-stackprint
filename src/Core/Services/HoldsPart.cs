// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>One part of what a config file holds: "3 MCP servers", "model claude-opus-5-5".</summary>
/// <param name="Page">The page that lists these ("Mcp", "Hooks"); null when no page does.</param>
public sealed record HoldsPart(string Text, string? Page = null);
