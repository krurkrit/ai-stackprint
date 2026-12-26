// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Languages;

/// <summary>A language on main: its bytes as git has them (the same on every system), the last commit that changed it and that commit's day.</summary>
internal sealed record PublishedFile(string Path, byte[] Bytes, string Commit, string Date);
