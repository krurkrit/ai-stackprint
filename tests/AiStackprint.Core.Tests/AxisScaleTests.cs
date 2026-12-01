// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

using Xunit;

namespace AiStackprint.Core.Tests;

public class AxisScaleTests
{
    [Theory]
    [InlineData(2_700_000, false, "", new[] { "0", "0.7M", "1.4M", "2.1M", "2.8M" })]   // 0.675M would add two digits: up to 2.8M
    [InlineData(1_500_000, false, "", new[] { "0", "0.4M", "0.8M", "1.2M", "1.6M" })]
    [InlineData(3_900_000, false, "", new[] { "0", "1M", "2M", "3M", "4M" })]
    [InlineData(2_400_000, false, "", new[] { "0", "0.6M", "1.2M", "1.8M", "2.4M" })]   // already even: the top stays
    [InlineData(450_000, false, "", new[] { "0", "120K", "240K", "360K", "480K" })]
    [InlineData(999, false, "", new[] { "0", "250", "500", "750", "1000" })]
    [InlineData(3, true, "", new[] { "0", "1", "2", "3", "4" })]   // tokens: no step under 1
    [InlineData(0.27, false, "$", new[] { "$0", "$0.07", "$0.14", "$0.21", "$0.28" })]
    [InlineData(2.7, false, "$", new[] { "$0", "$0.7", "$1.4", "$2.1", "$2.8" })]
    [InlineData(5_300_000_000, false, "", new[] { "0", "1.4B", "2.8B", "4.2B", "5.6B" })]
    public void The_top_rounds_up_to_four_even_steps_with_no_extra_digits(double max, bool whole, string prefix, string[] labels)
    {
        var a = AxisScale.For(max, whole: whole);

        Assert.True(a.Top >= max);
        Assert.Equal(labels, Enumerable.Range(0, 5).Select(i => a.Label(i, prefix)));
    }

    [Fact]
    public void Nothing_to_show_still_gives_an_axis() => Assert.Equal(4, AxisScale.For(0, whole: true).Top);
}
