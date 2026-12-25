// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>A folder AI apps ran in that is not in the project list (<see cref="ProjectFinder"/>).</summary>
/// <param name="Apps">The ids of the apps that ran there, the one with the most sessions first.</param>
/// <param name="Last">When its last session was written.</param>
/// <param name="Minor">Unlikely to be a project of its own: only one session, or a folder inside a project or inside another found folder.</param>
public sealed record FoundProject(string Path, IReadOnlyList<string> Apps, int Sessions, DateTime Last, bool Minor);
