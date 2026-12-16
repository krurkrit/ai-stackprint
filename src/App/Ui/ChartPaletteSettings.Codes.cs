// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Globalization;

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

/// <summary>Color codes in Chart colors: the box to paste one into a picker, and a color's codes with copy buttons.</summary>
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
    /// What a slot's pop-up shows (a generated swatch, a dot on the hue wheel): "Slot N", its codes to copy and, for a color past the palette,
    /// "Add to palette" (<paramref name="add"/>, as slot <paramref name="next"/>).
    /// </summary>
    private static StackPanel Details(int slot, Color c, Func<Control?> near, Action? add, int next)
    {
        var sp = new StackPanel
        {
            Spacing = Space.M,
            Children =
            {
                Row(new Border { Width = Sizes.Swatch, Height = Sizes.Swatch, CornerRadius = new CornerRadius(Radius.M), Background = new SolidColorBrush(c) },
                    Txt($"Slot {slot}", TextSize.Body, true).With(t => t.VerticalAlignment = VerticalAlignment.Center)),   // the color the codes are of
                Codes(code => Copy(near(), code), ("Hex", Rgb(c)), ("OKLCH", Lch(c)))
            }
        };
        if (add != null)
        {
            sp.Children.Add(Btn("Add to palette", add, true, "add").With(b => ToolTip.SetTip(b, $"Becomes slot {next}")));
        }

        return sp;
    }

    /// <summary>
    /// "Hex: #RRGGBB [copy]" and "OKLCH: oklch(…) [copy]", one under the other, the codes lined up; each copy button gives
    /// <paramref name="copy"/> the code beside it.
    /// </summary>
    private static Grid Codes(Action<string> copy, params (string Name, string Code)[] codes)
    {
        var g = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto"), ColumnSpacing = Space.M };
        for (var i = 0; i < codes.Length; i++)
        {
            var (name, code) = codes[i];
            g.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            Control[] cells =
            [
                Txt(name + ":", TextSize.Small, false, Muted),
                Txt(code, TextSize.Small).With(t => t.FontFamily = Theme.Mono),
                IconBtn("copy", $"Copy the {name} code", () => copy(code))
            ];
            for (var col = 0; col < cells.Length; col++)
            {
                cells[col].VerticalAlignment = VerticalAlignment.Center;
                Grid.SetRow(cells[col], i);
                Grid.SetColumn(cells[col], col);
                g.Children.Add(cells[col]);
            }
        }

        return g;
    }

    private static void Copy(Control? near, string text)
    {
        if (TopLevel.GetTopLevel(near) is { } top)
        {
            Toast.Copy(top, text, "Color");
        }
    }

    private static ColorView Picker(Color c) => new()
    {
        Color = c,
        IsAlphaVisible = false,
        IsAlphaEnabled = false,
        IsColorSpectrumVisible = true,
        IsComponentTextInputVisible = false,
        IsHexInputVisible = true
    };

    private static string Rgb(Color c) => $"#{c.R:X2}{c.G:X2}{c.B:X2}";

    /// <summary>The CSS form: oklch(L C H), lightness 0 to 1.</summary>
    private static string Lch(Color c)
    {
        var (l, ch, h) = Oklch.From(c.ToUInt32());
        return string.Create(CultureInfo.InvariantCulture, $"oklch({l:0.000} {ch:0.000} {h:0.0})");
    }
}
