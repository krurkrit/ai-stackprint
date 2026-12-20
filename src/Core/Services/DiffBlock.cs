// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>
/// One group of changed rows in a diff, as lines of each side's own text (1-based). A side with no lines in the block (<paramref name="LeftCount"/> or
/// <paramref name="RightCount"/> 0) has <c>Line</c> where they would go: the line they would come before.
/// </summary>
public sealed record DiffBlock(int Index, int LeftLine, int LeftCount, int RightLine, int RightCount);
