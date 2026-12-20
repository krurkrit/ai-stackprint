// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;
using Xunit;

namespace AiStackprint.Core.Tests;

/// <summary>The diff seen from each side's own text (two editors): how each line differs, the changed groups, and where a line sits in the other side.</summary>
public sealed class SideDiffTests
{
    [Fact]
    public void Each_line_says_how_it_differs_on_its_own_side()
    {
        var d = SideDiff.Of("a\nb\nc\nd", "a\nB\nc\nd\ne");

        Assert.Equal([DiffKind.Same, DiffKind.Changed, DiffKind.Same, DiffKind.Same], d.Left);
        Assert.Equal([DiffKind.Same, DiffKind.Changed, DiffKind.Same, DiffKind.Same, DiffKind.Added], d.Right);
        Assert.Equal([new DiffBlock(0, 2, 1, 2, 1), new DiffBlock(1, 5, 0, 5, 1)], d.Blocks);   // the second: nothing on the left, "e" on the right
    }

    [Fact]
    public void A_line_only_on_the_left_is_removed_and_the_right_block_says_where_it_would_go()
    {
        var d = SideDiff.Of("a\nx\nb", "a\nb");

        Assert.Equal([DiffKind.Same, DiffKind.Removed, DiffKind.Same], d.Left);
        Assert.Equal([DiffKind.Same, DiffKind.Same], d.Right);
        Assert.Equal(new DiffBlock(0, 2, 1, 2, 0), Assert.Single(d.Blocks));   // the right's "b" is line 2: x would go before it
    }

    [Fact]
    public void A_line_maps_to_the_line_at_the_same_place_on_the_other_side()
    {
        var d = SideDiff.Of("a\nx\ny\nb", "a\nb");

        Assert.Equal([1, 1, 1, 2], d.LeftToRight);
        Assert.Equal([1, 4], d.RightToLeft);
    }

    [Fact]
    public void Equal_texts_and_a_missing_side_and_texts_too_long_to_compare()
    {
        Assert.Empty(SideDiff.Of("a\nb", "a\nb").Blocks);
        var none = SideDiff.Of("a\nb", null);
        Assert.Equal([DiffKind.Removed, DiffKind.Removed], none.Left);
        Assert.Empty(none.Right);
        var big = string.Join('\n', Enumerable.Repeat("x", SetupDiff.Max + 1));
        Assert.Same(SideDiff.None, SideDiff.Of(big, "x"));
    }

    [Fact]
    public void Binary_files_are_told_from_text()
    {
        var dir = Directory.CreateTempSubdirectory("binary-").FullName;
        try
        {
            File.WriteAllBytes(Path.Combine(dir, "a.png"), [137, 80, 78, 71, 0, 1, 2]);
            File.WriteAllText(Path.Combine(dir, "SKILL.md"), "# text\n");
            Assert.True(SetupDiff.IsBinary(dir, "a.png"));
            Assert.False(SetupDiff.IsBinary(dir));
            Assert.False(SetupDiff.IsBinary(Path.Combine(dir, "missing")));
        }
        finally
        {
            Directory.Delete(dir, true);
        }
    }
}
