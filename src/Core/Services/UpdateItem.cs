// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>What a source found for one app, plugin or skill.</summary>
/// <param name="Kind">App, Plugin or Skill.</param>
/// <param name="Id">Stable within its kind and app (a package name, a plugin id, a skill path): how a row finds its result after a rescan.</param>
/// <param name="Status"><see cref="UpdateStatus"/>.</param>
/// <param name="Why">For <see cref="UpdateStatus.Unknown"/>: why it cannot be checked ("from a local folder", "no source recorded").</param>
/// <param name="Source">Where the latest version comes from, as shown ("npm package @openai/codex").</param>
public sealed record UpdateItem(string Kind, string Id, string Name, string App, string? Installed, string? Latest, string Status, string? Why = null, string? Source = null)
{
    /// <summary>How it was installed, when that decides the update command ("npm": a global npm package; <see cref="ToolSkillUpdates.Tool"/>: the skills tool). Only picks between commands built from the app's definition.</summary>
    public string? Via { get; init; }

    /// <summary>A skill from a git clone or a skills tool: how many of its files have your own changes (an update is refused); null when that cannot be told.</summary>
    public int? Changes { get; init; }

    public bool Available => Status == UpdateStatus.Available;
}
