// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Ui;

using Avalonia.Headless.XUnit;

using Xunit;

namespace AiStackprint.App.Tests;

/// <summary>Text takes Fluent UI 2's line heights (14/20, 12/16 …), scaled with the font size setting like the type sizes.</summary>
public sealed class LineHeightTests
{
    [Theory]
    [InlineData(10, 14)]
    [InlineData(12, 16)]
    [InlineData(13, 18)]
    [InlineData(14, 20)]
    [InlineData(16, 22)]
    [InlineData(20, 28)]
    [InlineData(24, 32)]
    [InlineData(32, 40)]
    public void Each_type_size_has_the_Fluent_line_height(double size, double line) => Assert.Equal(line, TextSize.Line(size));

    [AvaloniaFact]
    public void Body_text_and_titles_get_their_line_height()
    {
        Assert.Equal(W.Size(20), W.Txt("Body").LineHeight);
        Assert.Equal(W.Size(16), W.Txt("Hint", TextSize.Description).LineHeight);
        Assert.Equal(W.Size(TextSize.Line(TextSize.Page)), W.Title("Page", TextSize.Page).LineHeight, 0.5);
    }
}
