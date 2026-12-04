// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <param name="Kind">model, skill, mcp or file.</param>
/// <param name="Value">The model name, the skill name, the MCP server name, or the file path.</param>
public sealed record StepRef(string Kind, string Value);
