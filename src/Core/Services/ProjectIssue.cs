// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <param name="Apps">Ids of the apps it concerns; empty when it is about a file any app may read.</param>
/// <param name="File">The file it is about (full path), or null.</param>
public record ProjectIssue(IReadOnlyList<string> Apps, string? File, Finding Finding);
