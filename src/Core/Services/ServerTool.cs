// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>A tool an MCP server offers, as the server describes it (its first line).</summary>
public sealed record ServerTool(string Name, string Description);
