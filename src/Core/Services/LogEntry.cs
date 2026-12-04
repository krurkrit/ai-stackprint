// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>
/// One step of a session. Role: user | assistant | tool | result | thinking | system.
/// Lang: file extension for syntax highlighting (".sh", ".json", ".cs"…); Detail: a tool call's full input.
/// </summary>
public record LogEntry(string Role, string Text, DateTime? Time, bool SubAgent, string? Tool = null, string? Lang = null, string? Detail = null, string? Agent = null)
{
    /// <summary>The line of the file this step comes from, counted from the first line the parser was given (1-based); 0 = unknown. Set while a parser reads the lines as JSON.</summary>
    public long Line { get; init; } = LogParsers.CurrentLine;

    /// <summary>The file the step comes from when it is not the session file: a sub-agent's own file; <see cref="Line"/> counts in that file. Null = the session file.</summary>
    public string? Source { get; init; }

    /// <summary>The tokens (and so the cost) of the reply this step starts, once per reply; null when the log has none (not every format records them).</summary>
    public UsageEvent? Usage { get; init; }

    /// <summary>The app marked this step as failed (a tool result with <c>is_error</c>); only formats that say so set it.</summary>
    public bool Error { get; init; }

    /// <summary>A failed tool result, or a line of a text log at the error level.</summary>
    public bool IsError => Error || Role == "error";
}
