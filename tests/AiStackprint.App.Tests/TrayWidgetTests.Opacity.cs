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

public sealed partial class TrayWidgetTests
{
    [AvaloniaFact]
    public void A_click_on_the_opacity_value_lets_it_be_typed()
    {
        var h = Host();
        var panel = TraySettings.Widget(h.S, h.Limits, () => { }, () => true);
        var win = Ui.Show(panel);
        Dispatcher();
        var value = panel.GetVisualDescendants().OfType<TextBlock>().Single(t => t.Text == "80%");
        var at = value.TranslatePoint(new Avalonia.Point(value.Bounds.Width / 2, value.Bounds.Height / 2), win).GetValueOrDefault();
        win.MouseDown(at, MouseButton.Left);
        win.MouseUp(at, MouseButton.Left);
        Dispatcher();
        var box = panel.GetVisualDescendants().OfType<TextBox>().Single(t => t.Text == "80");
        box.Text = "5";   // under the least: kept in range
        box.RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = Key.Enter });
        Dispatcher();
        Assert.Equal(UsageWidget.OpacityMin, h.S.Settings.WidgetOpacity);
        Assert.Contains($"{UsageWidget.OpacityMin}%", Ui.Texts(panel));
        win.Close();
        h.Quit();
    }
}
