// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>A hook: a command (or a prompt) an app runs on an event, from a settings file, a hook file or a plugin. The command is shown masked.</summary>
/// <param name="Matcher">The tools or files it applies to; null = every one.</param>
/// <param name="What">The command line with secret-looking parts hidden, or the prompt's first line.</param>
/// <param name="Type">"command" or "prompt".</param>
public sealed record Hook(string Event, string? Matcher, string What, string Type, string File)
{
    public IReadOnlyList<string> Apps { get; init; } = [];
    public string Level { get; init; } = "User";
    public string? LevelLabel { get; init; }
    public string? Project { get; init; }
    /// <summary>The plugin that adds it; null when a settings or hook file names it.</summary>
    public string? Plugin { get; init; }
    /// <summary>The script it runs when that does not exist (masked), else null.</summary>
    public string? Missing { get; init; }
    public string? Note { get; init; }
    /// <summary>It runs a missing script, or downloads and runs code in one step.</summary>
    public bool Warn { get; init; }
    /// <summary>SHA-256 of its definition as written: a change means the command or its matcher changed. The text itself is not kept.</summary>
    public string Fingerprint { get; init; } = "";
    /// <summary>The event as shown and filtered: first letter capital, so "stop" and "Stop" (apps differ) are one event.</summary>
    public string EventLabel => Event.Length == 0 ? Event : char.ToUpperInvariant(Event[0]) + Event[1..];
    public string Name => Matcher is { Length: > 0 } m && m != "*" ? $"{Event} · {m}" : Event;
}
