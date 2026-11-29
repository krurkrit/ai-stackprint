// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

using Xunit;

namespace AiStackprint.Core.Tests;

public class WidgetPlacementTests
{
    private static readonly Box _hd = new(0, 0, 1920, 1040), _fourK = new(0, 0, 2560, 1400);

    [Fact]
    public void Near_the_bottom_right_it_keeps_its_gaps_from_the_right_and_bottom_on_a_bigger_screen()
    {
        var p = WidgetPlacement.Save(new(1920 - 16 - 300, 1040 - 16 - 200, 300, 200), _hd);
        Assert.Equal(("End", 16d, "End", 16d), (p.AnchorX, p.OffsetX, p.AnchorY, p.OffsetY));
        Assert.Equal((2560 - 16 - 300d, 1400 - 16 - 200d), WidgetPlacement.Restore(p, 300, 200, _fourK));
    }

    [Fact]
    public void A_widget_that_grows_grows_away_from_the_sides_it_is_kept_against()
    {
        var p = WidgetPlacement.Save(new(1920 - 16 - 300, 1040 - 16 - 200, 300, 200), _hd);
        Assert.Equal((1920 - 16 - 340d, 1040 - 16 - 260d), WidgetPlacement.Restore(p, 340, 260, _hd));   // a row more: the bottom right corner stays
    }

    [Fact]
    public void Near_the_top_left_it_keeps_its_gaps_from_the_left_and_top()
    {
        var p = WidgetPlacement.Save(new(40, 30, 300, 200), _hd);
        Assert.Equal(("Start", 40d, "Start", 30d), (p.AnchorX, p.OffsetX, p.AnchorY, p.OffsetY));
        Assert.Equal((40d, 30d), WidgetPlacement.Restore(p, 300, 200, _fourK));
    }

    [Fact]
    public void Near_the_middle_it_keeps_its_offset_from_the_middle()
    {
        var p = WidgetPlacement.Save(new(960 - 150 + 90, 520 - 100 - 70, 300, 200), _hd);   // its middle 90 right of and 70 above the screen's
        Assert.Equal(("Center", 90d, "Center", -70d), (p.AnchorX, p.OffsetX, p.AnchorY, p.OffsetY));
        Assert.Equal((1280 - 150 + 90d, 700 - 100 - 70d), WidgetPlacement.Restore(p, 300, 200, _fourK));
        var outside = WidgetPlacement.Save(new(960 - 150 + 110, 520 - 100 - 80, 300, 200), _hd);   // just past the bands: the nearer side
        Assert.Equal(("End", "Start"), (outside.AnchorX, outside.AnchorY));
    }

    [Fact]
    public void Put_back_on_a_smaller_screen_it_stays_wholly_inside()
    {
        var (x, y) = WidgetPlacement.Restore(new() { AnchorX = "Start", OffsetX = 2000, AnchorY = "Start", OffsetY = 1300 }, 300, 200, _hd);
        Assert.Equal((1620d, 840d), (x, y));
    }

    [Fact]
    public void The_screen_is_the_saved_one_else_the_one_holding_its_middle_else_the_nearest()
    {
        Box left = new(0, 0, 1920, 1040), right = new(1920, 0, 2560, 1400);
        Assert.Equal(1, WidgetPlacement.Screen([left, right], right));
        Assert.Equal(1, WidgetPlacement.Screen([left, right], new(1920, 0, 2560, 1380)));   // the taskbar grew: same screen
        Assert.Equal(0, WidgetPlacement.Screen([left], new(1920, 0, 2560, 1400)));          // unplugged: the one left
        Assert.Equal(-1, WidgetPlacement.Screen([], left));
    }
}
