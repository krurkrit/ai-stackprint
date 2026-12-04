// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>A file as it was when read: a result stays valid while the path, size and last-write time are the same.</summary>
public readonly record struct FileStamp(string Path, long Size, long Ticks);
