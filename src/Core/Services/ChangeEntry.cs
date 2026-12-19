// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>One file or skill folder a change wrote (<see cref="ChangeRecord"/>).</summary>
/// <param name="Path">Where it is.</param>
/// <param name="Copy">The copy of what was there before, relative to the backup folder; null: nothing was there (a restore removes it).</param>
/// <param name="After">The fingerprint of what was written (<see cref="ChangeBackups.Stamp"/>), null when nothing is there after it (a removed skill); a restore is refused when it holds something else now.</param>
/// <param name="IsFolder">A skill folder, not a file.</param>
public sealed record ChangeEntry(string Path, string? Copy, string? After, bool IsFolder = false);
