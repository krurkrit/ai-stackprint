// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Runtime.InteropServices;

using AiStackprint.Ui;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.VisualTree;

using Xunit;

namespace AiStackprint.App.Tests;

/// <summary>The tray menu's icons.</summary>
public sealed partial class TrayWidgetTests
{
    [AvaloniaTheory]
    [InlineData(1.0)]
    [InlineData(2.0)]
    public void A_menu_icon_shows_whole_in_its_menu_item_at_any_scale(double scale)
    {
        // Shown as the tray menu shows it (on Windows an Avalonia menu): a menu item with the glyph as its icon. With a higher-DPI bitmap only
        // the top-left part of the icon showed, so the window icon's bottom-right corner was empty.
        var w = new Window
        {
            Width = 200,
            Height = 80,
            Background = Brushes.White,
            Content = new MenuFlyoutPresenter { ItemsSource = new[] { new MenuItem { Header = "Open", Icon = new Image { Source = TrayIconArt.Glyph("window", dark: false, scale) } } } }
        };
        w.Show();
        Dispatcher();
        var icon = w.GetVisualDescendants().OfType<Image>().Single();
        var from = icon.TranslatePoint(default, w)!.Value;
        var to = icon.TranslatePoint(new Point(icon.Bounds.Width, icon.Bounds.Height), w)!.Value;   // as shown: the icon box scales it
        var ink = Ink(w.CaptureRenderedFrame()!);
        w.Close();

        int left = (int)Math.Round(from.X), right = (int)Math.Round(to.X), bottom = (int)Math.Round(to.Y);
        int quarter = (right - left) / 4;
        Assert.True(Any(ink, right - quarter, bottom - quarter, right, bottom), "the bottom-right corner of the window icon shows");   // cropped: empty
    }

    [AvaloniaFact]
    public void The_tray_menu_is_narrow()
    {
        // Drawn as Windows shows it (an Avalonia menu), with alerts paused: the widest item is "Resume (paused to HH:mm)"
        var h = Host();
        h.PauseAlerts(true);

        var items = h.Tray!.CurrentMenu!.Items.Select(i => i is NativeMenuItemSeparator ? (Control)new Separator()
            : new MenuItem { Header = ((NativeMenuItem)i).Header, Icon = new Image { Source = ((NativeMenuItem)i).Icon } }).ToList();
        var w = new Window { SizeToContent = SizeToContent.WidthAndHeight, Content = new MenuFlyoutPresenter { ItemsSource = items } };
        w.Show();
        Dispatcher();
        var size = w.Bounds.Size;
        if (_out != null)
        {
            Directory.CreateDirectory(_out);
            w.CaptureRenderedFrame()?.Save(Path.Combine(_out, "feature-tray-menu.png"), new Avalonia.Media.Imaging.PngBitmapEncoderOptions());
            File.WriteAllText(Path.Combine(_out, "tray-menu-size.txt"), $"{size.Width} x {size.Height}");
        }

        w.Close();
        var rows = w.GetVisualDescendants().OfType<MenuItem>().Select(m => m.Bounds.Height).ToList();
        Assert.True(size.Width <= Widths.Widget, $"the menu is {size.Width} wide");
        Assert.All(rows, r => Assert.True(r <= Sizes.TrayRow, $"a menu row is {r} tall"));
        h.Quit();
    }

    /// <summary>Which pixels of a frame are darker than a white background.</summary>
    private static bool[,] Ink(Avalonia.Media.Imaging.Bitmap frame)
    {
        int wide = frame.PixelSize.Width, high = frame.PixelSize.Height;
        var pixels = new byte[wide * high * 4];
        var at = GCHandle.Alloc(pixels, GCHandleType.Pinned);
        try
        {
            frame.CopyPixels(new PixelRect(0, 0, wide, high), at.AddrOfPinnedObject(), pixels.Length, wide * 4);
        }
        finally
        {
            at.Free();
        }

        var ink = new bool[wide, high];
        for (var y = 0; y < high; y++)
        {
            for (var x = 0; x < wide; x++)
            {
                var i = ((y * wide) + x) * 4;
                ink[x, y] = pixels[i + 3] > 0 && pixels[i] + pixels[i + 1] + pixels[i + 2] < 3 * 180;
            }
        }

        return ink;
    }

    private static bool Any(bool[,] ink, int x0, int y0, int x1, int y1)
    {
        for (var y = y0; y < y1; y++)
        {
            for (var x = x0; x < x1; x++)
            {
                if (ink[x, y])
                {
                    return true;
                }
            }
        }

        return false;
    }
}
