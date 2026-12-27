// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Models;

/// <summary>The app's own command for its MCP servers.</summary>
public class ServerCommands
{
    /// <summary>The file whose servers the command manages.</summary>
    public string File { get; set; } = "";

    /// <summary>One argument each; {server} and {scope} (user, or local for one kept per project) are filled in.</summary>
    public List<string> Remove { get; set; } = [];
}
