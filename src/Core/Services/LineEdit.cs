// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>
/// Lines the agent added and removed in one file on one day (Lines changed), from its successful edits in a session log. <see cref="Session"/> is the
/// log file, set when the usage is read; the cache keeps one row per day, project and file.
/// </summary>
public sealed record LineEdit(DateOnly Day, string Project, string File, int Added, int Removed, string Session = "");
