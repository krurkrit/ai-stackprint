// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

using Xunit;

namespace AiStackprint.Core.Tests;

public class ColorCodeTests
{
    [Theory]
    [InlineData("#1958BB", 0xFF1958BBu)]
    [InlineData("1958bb", 0xFF1958BBu)]
    [InlineData("  #1958BB  ", 0xFF1958BBu)]
    [InlineData("#abc", 0xFFAABBCCu)]
    [InlineData("#801958BB", 0xFF1958BBu)]   // opacity dropped: chart colors are opaque
    [InlineData("rgb(25, 88, 187)", 0xFF1958BBu)]
    [InlineData("RGB(25 88 187)", 0xFF1958BBu)]
    public void Hex_and_rgb_codes_read_as_that_color(string text, uint argb) => Assert.Equal(argb, ColorCode.Parse(text));

    [Theory]
    [InlineData("oklch(0.480 0.169 260.0)")]
    [InlineData("oklch(48% 0.169 260deg)")]
    [InlineData("OKLCH(0.48, 0.169, 260)")]
    public void An_oklch_code_reads_as_the_color_it_names(string text)
    {
        var (l, c, h) = Oklch.From(ColorCode.Parse(text)!.Value);
        Assert.Equal(.48, l, 2);
        Assert.Equal(.169, c, 2);
        Assert.InRange(h, 259, 261);
    }

    [Fact]
    public void The_apps_own_copied_oklch_code_reads_back_as_the_same_color()
    {
        var (l, c, h) = Oklch.From(0xFF6460C2);
        var code = string.Create(System.Globalization.CultureInfo.InvariantCulture, $"oklch({l:0.000} {c:0.000} {h:0.0})");
        Assert.Equal(0xFF6460C2u, ColorCode.Parse(code));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("#12345")]
    [InlineData("#GGGGGG")]
    [InlineData("rgb(300, 0, 0)")]
    [InlineData("oklch(0.5 0.1)")]
    [InlineData("oklch(0.5 0.1 120")]
    [InlineData("blue")]
    public void Anything_else_is_not_a_color(string? text) => Assert.Null(ColorCode.Parse(text));
}
