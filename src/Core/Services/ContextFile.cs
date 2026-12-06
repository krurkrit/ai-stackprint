// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <param name="Via">The file that imports this one (@path).</param>
/// <param name="Kept">Bytes or characters the app keeps when it cuts the file (null = all of it; 0 = not loaded).</param>
/// <param name="Counted">false when the app's limit does not count this file (Codex: the global AGENTS.md).</param>
/// <param name="Patterns">For <see cref="LoadWhen.Conditional"/>: the file patterns it applies to, relative to the project.</param>
public record ContextFile(string Path, LoadWhen Load, long Bytes, int Chars, string? Via = null, string? Note = null, long? Kept = null, bool Counted = true,
    IReadOnlyList<string>? Patterns = null)
{
    /// <summary>Kept short (<see cref="Kept"/>) because the app's limit was reached, not by a cap of its own (Claude Code's auto memory).</summary>
    public bool Cut { get; init; }

    public int Tokens => Chars / 4;   // rough: about four characters per token
}
