// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>What one test of an MCP server found. Kept in memory only.</summary>
/// <param name="Text">Why it does not work, or null.</param>
public sealed record ServerTestResult(ServerTestResult.Outcome Is, long Ms, Phrase? Text)
{
    /// <summary>NotStarted: its program, or what it needs, is not there or ended. NotConnected: its address does not answer as a server. NoAnswer: the time was over.</summary>
    public enum Outcome { Works, NotStarted, NotConnected, NoAnswer, SignIn }

    public IReadOnlyList<ServerTool> Tools { get; init; } = [];

    /// <summary>What the descriptions of all tools take in a session, about four characters each.</summary>
    public int Tokens { get; init; }

    /// <summary>The last lines the program wrote, secrets hidden; empty when there are none.</summary>
    public string Output { get; init; } = "";
}
