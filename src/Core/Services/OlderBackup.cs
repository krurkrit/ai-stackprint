// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>A backup folder kept before changes had records (<see cref="ChangeBackups.Older"/>): where it came from is not known, so it is only shown.</summary>
/// <param name="When">From the folder's name, else when the folder was made.</param>
/// <param name="Kind">A <see cref="ChangeKind"/> guessed from where it is, or the start of its name.</param>
/// <param name="Name">What it holds ("settings.json", "draft-skill").</param>
/// <param name="Folder">The folder.</param>
public sealed record OlderBackup(DateTime When, string Kind, string Name, string Folder);
