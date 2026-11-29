// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Ui;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.VisualTree;

using Xunit;

namespace AiStackprint.App.Tests;

/// <summary>Moving the usage widget with the pointer.</summary>
public sealed partial class TrayWidgetTests
{
    [AvaloniaFact]
    public void A_press_anywhere_but_a_button_drags_the_widget()
    {
        var h = Host(set: s => s.WidgetEnabled = true);
        var w = h.Widget!;
        Dispatcher();
        var drags = 0;
        w.Move = _ => drags++;
        w.MouseDown(new Point(Space.XS, Space.XS), MouseButton.Left);   // the padding, where only the background layer is
        w.MouseUp(new Point(Space.XS, Space.XS), MouseButton.Left);
        w.MouseDown(new Point(w.Bounds.Width / 2, w.Bounds.Height - Space.XS), MouseButton.Left);   // below the last row
        w.MouseUp(new Point(w.Bounds.Width / 2, w.Bounds.Height - Space.XS), MouseButton.Left);
        Assert.Equal(2, drags);
        var gear = w.GetVisualDescendants().OfType<Button>().First();
        var mid = gear.TranslatePoint(new Point(gear.Bounds.Width / 2, gear.Bounds.Height / 2), w)!.Value;
        w.MouseDown(mid, MouseButton.Left);   // a button keeps its press
        w.MouseUp(mid, MouseButton.Left);
        Assert.Equal(2, drags);
        h.Quit();
    }

    [AvaloniaFact]
    public void The_place_a_drag_left_the_widget_is_kept_even_if_it_is_hidden_at_once_and_it_shows_there_again()
    {
        var h = Host(set: s => s.WidgetEnabled = true);
        var w = h.Widget!;
        Dispatcher();
        var to = new PixelPoint(w.Position.X - 40, w.Position.Y - 30);
        w.Move = _ => w.Position = to;   // the drag: on Windows it returns when the button is let go
        w.MouseDown(new Point(Space.XS, Space.XS), MouseButton.Left);
        w.MouseUp(new Point(Space.XS, Space.XS), MouseButton.Left);
        h.ShowWidget(false);   // within the second the save used to wait
        Dispatcher();
        Assert.NotNull(h.S.State.WidgetPosition);   // kept as the side it is near and the gap from it (WidgetPlacementTests)
        h.ShowWidget(true);
        Dispatcher();
        Assert.Equal(to, h.Widget!.Position);
        h.Quit();
    }
}
