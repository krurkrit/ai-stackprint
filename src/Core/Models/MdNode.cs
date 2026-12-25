// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Models;

/// <summary>A block of a previewed Markdown document; blocks nest (a list in a quote, code in a list item).</summary>
public sealed record MdNode(MdNodeKind Kind)
{
    public IReadOnlyList<MdRun> Runs { get; init; } = [];
    public IReadOnlyList<MdNode> Children { get; init; } = [];

    /// <summary>A heading's level; an ordered list's first number.</summary>
    public int Level { get; init; }

    public bool Ordered { get; init; }

    /// <summary>A task list item's box: ticked or not; null for an ordinary item.</summary>
    public bool? Done { get; init; }

    /// <summary>The text of a code block.</summary>
    public string Code { get; init; } = "";

    /// <summary>A code block's language; a heading's id, as "#id" links name it.</summary>
    public string Info { get; init; } = "";
}
