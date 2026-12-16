// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>Color codes in Chart colors: the box to paste one into a picker, and a slot's pop-up with its code.</summary>
internal static partial class ChartPaletteSettings
{
    /// <summary>
    /// A box above a picker to paste or type a code (#RRGGBB, rgb(…), oklch(…)): a code that reads moves the picker to it; a paste, or Enter,
    /// applies it at once (<paramref name="apply"/>), so the swatches and hue wheel show it without closing the picker first.
    /// </summary>
    private static TextBox CodeBox(ColorView view, Action<Color> apply)
    {
        var box = new TextBox
        {
            Text = Rgb(view.Color),
            PlaceholderText = "Paste #RRGGBB or oklch(…)",
            FontFamily = Theme.Mono
        };
        ToolTip.SetTip(box, "Paste or type a color code: #RRGGBB, rgb(r, g, b) or oklch(L C H). Enter applies it.");
        Color? Read() => ColorCode.Parse(box.Text) is { } v ? Color.FromUInt32(v) : null;
        var fromBox = false;
        var typed = false;   // the change is a key typed (a letter, Backspace, Delete): wait for Enter; any other while the box has focus is a paste
        box.AddHandler(InputElement.TextInputEvent, (_, e) => typed = e.Text?.Length == 1, RoutingStrategies.Tunnel);
        box.AddHandler(InputElement.KeyDownEvent, (_, e) => typed |= e.Key is Key.Back or Key.Delete, RoutingStrategies.Tunnel);
        box.TextChanged += (_, _) =>
        {
            var pasted = box.IsFocused && !typed;
            typed = false;
            if (Read() is not { } c)
            {
                return;
            }

            fromBox = true;
            view.Color = c;
            fromBox = false;
            if (pasted)
            {
                Dispatcher.UIThread.Post(() => apply(c));   // after the box has the text: applying rebuilds the page
            }
        };
        view.ColorChanged += (_, e) =>
        {
            if (!fromBox && !box.IsFocused)
            {
                box.Text = Rgb(e.NewColor);   // the picker moved: its code
            }
        };
        box.KeyDown += (_, e) =>
        {
            if (e.Key == Key.Enter && Read() is { } c)
            {
                e.Handled = true;
                apply(c);
            }
        };

        return box;
    }

    /// <summary>
    /// What a slot's pop-up shows (a generated swatch, a dot on the hue wheel): its color and its code (selectable, so it can still be copied) on
    /// one line and, for a color past the palette, "Add to palette" under them (<paramref name="add"/>, as slot <paramref name="next"/>). The slot
    /// number is in the swatch's or dot's tooltip.
    /// </summary>
    private static StackPanel Details(Color c, Action? add, int next)
    {
        var line = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto"), ColumnSpacing = Space.M };
        Control[] cells =
        [
            new Border { Width = Sizes.Swatch, Height = Sizes.Swatch, CornerRadius = new CornerRadius(Radius.M), Background = new SolidColorBrush(c) },
            Sel(Rgb(c), TextSize.Body).With(t => t.FontFamily = Theme.Mono)
        ];
        for (var n = 0; n < cells.Length; n++)
        {
            cells[n].VerticalAlignment = VerticalAlignment.Center;
            Grid.SetColumn(cells[n], n * 2);   // the color at the left, the code at the right
            line.Children.Add(cells[n]);
        }

        var sp = new StackPanel { Spacing = Space.M, Children = { line } };   // as wide as its content
        if (add != null)
        {
            sp.Children.Add(Btn("Add to palette", add, true).With(b =>
            {
                b.HorizontalAlignment = HorizontalAlignment.Stretch;   // as wide as the line above
                b.HorizontalContentAlignment = HorizontalAlignment.Center;
                ToolTip.SetTip(b, $"Becomes slot {next}");
            }));
        }

        return sp;
    }
    /// <summary>A palette color's picker: spectrum, swatches, RGB/HSV and OKLCH (<see cref="OklchTab"/>); its code is in the box above it.</summary>
    private static ColorView Picker(Color c) => new ColorView
    {
        Color = c,
        IsAlphaVisible = false,
        IsAlphaEnabled = false,
        IsColorSpectrumVisible = true,
        IsComponentTextInputVisible = false,
        IsHexInputVisible = false   // the code is in the box above the picker
    }.With(OklchTab.Add);

    private static string Rgb(Color c) => $"#{c.R:X2}{c.G:X2}{c.B:X2}";

}
