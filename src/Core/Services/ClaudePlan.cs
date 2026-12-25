// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>A plan Claude Code wrote in a session of a project (<see cref="ClaudePlans"/>).</summary>
/// <param name="Title">Its first heading, else the file's name.</param>
/// <param name="Session">The log of the first session that names it.</param>
public sealed record ClaudePlan(string Path, string Title, DateTime Modified, string Session);
