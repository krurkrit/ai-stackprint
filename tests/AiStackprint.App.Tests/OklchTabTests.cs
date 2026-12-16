// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;
using AiStackprint.Ui;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.LogicalTree;
using Avalonia.Media;
using Avalonia.VisualTree;

using Xunit;

namespace AiStackprint.App.Tests;

/// <summary>The OKLCH tab of a color picker: L, C and H sliders and boxes.</summary>
public sealed class OklchTabTests
{
    private static (Window Window, ColorView View, TabControl Tabs, OklchTab Tab) Show(Color c)
    {
        var view = new ColorView { Color = c, IsAlphaVisible = false, IsAlphaEnabled = false };
        OklchTab.Add(view);
        var w = Ui.Show(view);
        var tabs = view.GetVisualDescendants().OfType<TabControl>().First();
        var item = tabs.Items.OfType<TabItem>().Last();
        tabs.SelectedItem = item;
        Avalonia.Threading.Dispatcher.UIThread.RunJobs();
        return (w, view, tabs, (OklchTab)item.Content!);
    }

    private static (double L, double C, double H) Lch(ColorView v) => Oklch.From(Color.FromRgb(v.Color.R, v.Color.G, v.Color.B).ToUInt32());

    private static string[] Boxes(OklchTab tab) => [.. tab.GetLogicalDescendants().OfType<TextBox>().Select(b => b.Text ?? "")];

    [AvaloniaFact]
    public void The_picker_gets_an_oklch_tab_after_its_own_with_the_colors_numbers()
    {
        var (_, view, tabs, tab) = Show(Color.Parse("#1958BB"));
        Assert.Equal("OKLCH", ((TextBlock)tabs.Items.OfType<TabItem>().Last().Header!).Text);
        Assert.True(tabs.ItemCount >= 4);   // spectrum, swatches, RGB/HSV, then OKLCH
        Assert.Equal(["0.482", "0.169", "259.7°"], Boxes(tab));
        Assert.Equal(Color.Parse("#1958BB"), view.Color);   // shown, not changed
    }

    [AvaloniaFact]
    public void Lightness_and_chroma_keep_the_hue_and_a_gray_keeps_it_too()
    {
        var (_, view, _, tab) = Show(Color.Parse("#1958BB"));
        var hue = Lch(view).H;
        tab.Set(0, .65);
        Assert.Equal(.65, Lch(view).L, .005);
        Assert.Equal(hue, Lch(view).H, 1.0);
        tab.Set(1, 0);
        Assert.True(Lch(view).C < .01);
        tab.Set(1, .1);   // back from gray: the same hue
        Assert.Equal(hue, Lch(view).H, 1.0);
    }

    [AvaloniaFact]
    public void Past_what_a_screen_shows_the_color_keeps_the_most_chroma_it_can_and_the_slider_its_value()
    {
        var (_, view, _, tab) = Show(Color.Parse("#1958BB"));
        tab.Set(2, 140);   // green at this lightness and chroma: past sRGB
        Assert.Null(Oklch.To(tab.Value(0), tab.Value(1), 140));
        Assert.Equal(140, Lch(view).H, 1.0);
        Assert.True(Lch(view).C < tab.Value(1));
        Assert.Equal(.169, tab.Value(1), .001);   // turning back to blue gives the old chroma again
    }

    [AvaloniaFact]
    public void A_number_typed_or_a_click_on_a_bar_sets_it_and_a_color_picked_elsewhere_shows()
    {
        var (w, view, _, tab) = Show(Color.Parse("#1958BB"));
        var box = tab.GetLogicalDescendants().OfType<TextBox>().Last();
        box.Text = "30";
        box.RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = Key.Enter });
        Assert.Equal(30, Lch(view).H, 1.0);

        var bars = tab.GetVisualDescendants().OfType<Canvas>().ToList();
        var lightness = bars[0];
        var at = lightness.TranslatePoint(new Point(lightness.Bounds.Width * .7, lightness.Bounds.Height / 2), w)!.Value;
        w.MouseDown(at, MouseButton.Left);
        w.MouseUp(at, MouseButton.Left);
        Assert.Equal(.7, tab.Value(0), .01);

        view.Color = Color.Parse("#056A3E");   // from the spectrum, or a pasted code
        Assert.Equal(Oklch.From(0xFF056A3E).H, tab.Value(2), .1);
    }
}
