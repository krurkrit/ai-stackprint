// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <param name="Counts">What this project's scan found inside, by item kind (Skill, Command, Agent, Plugin) or config type (Settings, MCP servers, Instructions, Ignore).</param>
/// <param name="Capped">Files and Bytes stop at <see cref="AiFolders.MaxFiles"/> files.</param>
public record AiFolder(string Name, string Path, List<string> Apps, Dictionary<string, int> Counts, int Files, long Bytes, bool Capped);
