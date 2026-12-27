// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>An MCP server an app's config file or a plugin starts or connects to, or an LSP server (<see cref="Kind"/>) the app starts for code intelligence.</summary>
/// <param name="What">The command line (secret-looking parts hidden) or the server address.</param>
/// <param name="Note">Not pinned, key in plain text, env names, disabled; null when there is nothing to say.</param>
/// <param name="Warn">It runs a package without a fixed version, or a key is stored in plain text.</param>
public sealed record McpServer(string Name, string What, string File, Phrase? Note, bool Warn)
{
    /// <summary>"MCP" (tools for the model) or "LSP" (a language server the agent uses for diagnostics and navigation).</summary>
    public string Kind { get; init; } = "MCP";
    /// <summary>The plugin that adds it; null when a config file names it.</summary>
    public string? Plugin { get; init; }
    public IReadOnlyList<string> Apps { get; init; } = [];
    public string Level { get; init; } = "User";
    public string? LevelLabel { get; init; }
    /// <summary>The project folder: for Project and Local files, and for servers an app keeps per project in a user file (~/.claude.json).</summary>
    public string? Project { get; init; }
    /// <summary>SHA-256 of the server's definition as written in the file: a change means its command, address, arguments or environment changed. The text itself is not kept.</summary>
    public string Fingerprint { get; init; } = "";
    /// <summary>Turned off in its file: the app does not start it.</summary>
    public bool Off { get; init; }
}
