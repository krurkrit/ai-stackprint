// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>
/// A diff seen from each side's own text, for two editors: how each line of the left and of the right differs (<see cref="DiffKind.Same"/>, changed, or
/// only on this side), the changed groups with their lines, and where a line of one side sits in the other (so the two scroll together).
/// </summary>
/// <param name="Left">One entry per line of the left text: <see cref="DiffKind.Same"/>, <see cref="DiffKind.Changed"/> or <see cref="DiffKind.Removed"/> (only on the left).</param>
/// <param name="Right">One entry per line of the right text: <see cref="DiffKind.Same"/>, <see cref="DiffKind.Changed"/> or <see cref="DiffKind.Added"/> (only on the right).</param>
/// <param name="LeftToRight">For each left line, the right line at the same place in the diff (at least 1).</param>
/// <param name="RightToLeft">For each right line, the left line at the same place (at least 1).</param>
public sealed record SideDiff(IReadOnlyList<DiffKind> Left, IReadOnlyList<DiffKind> Right, IReadOnlyList<DiffBlock> Blocks, IReadOnlyList<int> LeftToRight, IReadOnlyList<int> RightToLeft)
{
    public static readonly SideDiff None = new([], [], [], [], []);

    /// <summary>The two texts can be compared (neither is longer than <see cref="SetupDiff.Max"/> lines).</summary>
    public static bool Comparable(string? left, string? right) => SetupDiff.Count(left) <= SetupDiff.Max && SetupDiff.Count(right) <= SetupDiff.Max;

    /// <summary>The diff of two texts (lines as <see cref="SetupDiff.Aligned"/> splits them); <see cref="None"/> when they are too long to compare.</summary>
    public static SideDiff Of(string? left, string? right) => Comparable(left, right) ? Of(SetupDiff.Aligned(left, right)) : None;

    public static SideDiff Of(IReadOnlyList<DiffRow> rows)
    {
        List<DiffKind> left = [], right = [];
        List<int> toRight = [], toLeft = [];
        List<DiffBlock> blocks = [];
        int l = 0, r = 0, open = -1, leftLine = 0, rightLine = 0, leftCount = 0, rightCount = 0;
        void Close()
        {
            if (open >= 0)
            {
                blocks.Add(new DiffBlock(open, leftLine, leftCount, rightLine, rightCount));
            }
        }

        foreach (var row in rows)
        {
            if (row.Block != open)
            {
                Close();
                (open, leftLine, rightLine, leftCount, rightCount) = (row.Block, l + 1, r + 1, 0, 0);
            }

            var kind = row.Kind;
            if (row.Left != null)
            {
                l++;
                leftCount += row.Block >= 0 ? 1 : 0;
                left.Add(kind == DiffKind.Same ? DiffKind.Same : kind == DiffKind.Removed ? DiffKind.Removed : DiffKind.Changed);
            }

            if (row.Right != null)
            {
                r++;
                rightCount += row.Block >= 0 ? 1 : 0;
                right.Add(kind == DiffKind.Same ? DiffKind.Same : kind == DiffKind.Added ? DiffKind.Added : DiffKind.Changed);
            }

            if (row.Left != null)
            {
                toRight.Add(Math.Max(1, r));
            }

            if (row.Right != null)
            {
                toLeft.Add(Math.Max(1, l));
            }
        }

        Close();
        return new(left, right, blocks, toRight, toLeft);
    }
}
