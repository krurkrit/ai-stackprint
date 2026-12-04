// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Models;

/// <summary>Where an app writes logs: a file, or a folder searched for <see cref="Pattern"/> up to <see cref="Depth"/> levels down.</summary>
public class LogSource
{
    public string Path { get; set; } = "";
    public string Pattern { get; set; } = "*.log";
    public int Depth { get; set; }
    public string Label { get; set; } = "Logs";        // e.g. Logs, Sessions, MCP
    public string Level { get; set; } = "User";        // Project paths are relative to a project folder
    public string? Os { get; set; }
    public string? Format { get; set; }                // parser for the Conversation view (claude-session, codex-session)
    public string? Account { get; set; }               // names whose logs these are when several accounts use the app (Usage card gets a filter)
}
