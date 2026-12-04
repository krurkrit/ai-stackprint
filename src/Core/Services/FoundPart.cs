// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>Something found in an app's config folder.</summary>
/// <param name="Kind">skills, commands, agents, instructions, settings, mcp, hooks or logs.</param>
/// <param name="Rel">Path relative to the config folder ("" = the folder itself), with forward slashes.</param>
/// <param name="Folder">A folder (true) or a file.</param>
public sealed record FoundPart(string Kind, string Rel, bool Folder);
