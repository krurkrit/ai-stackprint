// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <param name="Level">Heading level, or list nesting depth.</param>
/// <param name="Rows">Table cells, header row first.</param>
/// <param name="Num">The number of a numbered item.</param>
public record MdBlock(MdKind Kind, string Text, int Level = 0, List<List<string>>? Rows = null, string? Num = null);
