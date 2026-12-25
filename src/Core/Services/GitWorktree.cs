// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>A linked worktree of a repository: its folder and the branch it is on (null: a detached HEAD).</summary>
public sealed record GitWorktree(string Folder, string? Branch);
