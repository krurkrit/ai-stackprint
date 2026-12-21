// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Globalization;

using AiStackprint.Services;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>
/// An "OKLCH" tab in a color picker, after its spectrum, swatches and RGB/HSV tabs: L (lightness), C (chroma) and H (hue) sliders and boxes. Each
/// bar shows what its slider gives with the other two as they are; what a screen cannot show there is striped, and the color then keeps the most
/// chroma it can. Moving L or C keeps the hue (a gray keeps the last one). The color is still saved as hex (mockup <c>docs/mockups/oklch-tab.png</c>).
/// </summary>
internal sealed partial class OklchTab : StackPanel
{
    internal const double MaxChroma = .37;   // past what sRGB shows anywhere (about 0.32), as on oklch.com
    private const double Gray = 1e-4, NumberWidth = 72;

    private readonly ColorView _view;
    private readonly (Track Bar, TextBox Box)[] _rows = new (Track, TextBox)[3];
    private double _l, _c, _h;   // what the sliders say: the color is the most of it a screen can show
    private bool _setting;

    private OklchTab(ColorView view)
    {
        _view = view;
        Spacing = Space.M;
        Margin = new Thickness(0, Space.L, 0, 0);
        string[] names = ["L", "C", "H"];
        string[] tips = ["Lightness: black to white", "Chroma: gray to the most vivid", "Hue: 0 to 360°, as on the hue wheel"];
        for (var k = 0; k < 3; k++)
        {
            var at = k;
            var bar = new Track(this, k);
            var box = new TextBox { Width = NumberWidth, FontFamily = Ui.Theme.Mono, HorizontalContentAlignment = HorizontalAlignment.Right };
            box.KeyDown += (_, e) =>
            {
                if (e.Key == Key.Enter)
                {
                    Typed(at, box);
                }
            };
            box.LostFocus += (_, _) => Typed(at, box);
            _rows[k] = (bar, box);
            var row = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto"), ColumnSpacing = Space.M };
            Control[] cells = [Txt(names[k], TextSize.Body, true), bar, box];
            for (var col = 0; col < cells.Length; col++)
            {
                cells[col].VerticalAlignment = VerticalAlignment.Center;
                Grid.SetColumn(cells[col], col);
                row.Children.Add(cells[col]);
            }

            ToolTip.SetTip(row, tips[k]);
            Children.Add(row);
        }

        Children.Add(Txt("Striped: a screen can't show it with the other two as they are; the color then keeps the most chroma it can.", TextSize.Description, false, Muted)
            .With(t => t.TextWrapping = TextWrapping.Wrap));
        Read(view.Color);
        view.ColorChanged += (_, e) =>
        {
            if (!_setting)
            {
                Read(e.NewColor);   // picked on another tab, or pasted
            }
        };
    }

    /// <summary>Adds the tab to <paramref name="view"/>, after its own, once its template is made.</summary>
    public static void Add(ColorView view) => view.TemplateApplied += (_, e) =>
    {
        if (e.NameScope.Find<TabControl>("PART_TabControl") is { } tabs && !tabs.Items.OfType<TabItem>().Any(t => t.Content is OklchTab))
        {
            tabs.Items.Add(new TabItem { Header = Txt("OKLCH", TextSize.Badge, true), Content = new OklchTab(view) });
        }
    };

    /// <summary>Lightness, chroma or hue (0, 1, 2) as the sliders have it.</summary>
    internal double Value(int k) => k switch { 0 => _l, 1 => _c, _ => _h };

    internal static double Max(int k) => k switch { 0 => 1, 1 => MaxChroma, _ => 360 };

    /// <summary>A slider moved or a number typed: the picker takes the color (as much chroma as a screen shows), the rest is kept.</summary>
    internal void Set(int k, double v)
    {
        v = Math.Clamp(v, 0, Max(k));
        switch (k)
        {
            case 0: _l = v; break;
            case 1: _c = v; break;
            default: _h = v % 360; break;
        }

        _setting = true;
        _view.Color = Color.FromUInt32(Oklch.Fit(_l, _c, _h));
        _setting = false;
        Show();
    }

    private void Read(Color c)
    {
        var (l, ch, h) = Oklch.From(Color.FromRgb(c.R, c.G, c.B).ToUInt32());
        _l = l;
        _c = ch;
        _h = ch < Gray ? _h : h;
        Show();
    }

    private void Typed(int k, TextBox box)
    {
        if (double.TryParse(box.Text?.TrimEnd('°').Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var v) && Math.Abs(v - Value(k)) > Gray)
        {
            Set(k, v);
        }
        else
        {
            Show();   // not a number: back to the value
        }
    }

    private void Show()
    {
        for (var k = 0; k < 3; k++)
        {
            _rows[k].Box.Text = k == 2 ? _h.ToString("0.0", CultureInfo.InvariantCulture) + "°" : Value(k).ToString("0.000", CultureInfo.InvariantCulture);
            _rows[k].Bar.Moved();
        }
    }
}
