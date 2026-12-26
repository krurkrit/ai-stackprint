// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Languages;

/// <summary>One file a pull request changes, as git says it.</summary>
/// <param name="Status">A (added), M (changed), D (deleted), T (another kind of file); a rename is a D and an A.</param>
/// <param name="Mode">git's mode after the change; 100644 is a plain file.</param>
/// <param name="Before">Its bytes before; null when it was not there or was not read.</param>
/// <param name="After">Its bytes after; null when it is gone or was not read (<paramref name="Size"/> says how large it is).</param>
internal sealed record ChangedFile(char Status, string Path, string Mode, long Size, byte[]? Before, byte[]? After);
