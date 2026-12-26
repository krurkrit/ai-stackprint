// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>An MCP server or hook a project config file starts.</summary>
/// <param name="Kind">"MCP server", "LSP server" or "Hook".</param>
/// <param name="What">The command line (secret-looking parts hidden) or the server address.</param>
public record ProjectProgram(string Kind, string Name, string What, string File, Phrase? Note)
{
    /// <summary>It runs a package without a fixed version.</summary>
    public bool NotPinned => Note?.Says(McpServers.NotPinned) == true;
}
