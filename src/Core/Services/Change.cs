// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <param name="What">Added, Removed or Edited (config files whose time changed; skills and plugins whose files or version changed; servers and hooks whose definition changed).</param>
public record Change(string What, string Kind, string Name, string App, string Path)
{
    /// <summary>What changed in an edit: "version 1.2 → 1.3", "files changed", "command or address changed", "command changed"; null when only the time changed.</summary>
    public Phrase? Detail { get; init; }

    /// <summary>The plugin it is part of.</summary>
    public string? Plugin { get; init; }
}
