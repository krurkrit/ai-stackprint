// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>One color's editor: the hex box with its swatch and picker, opacity, reset and the contrast note.</summary>
internal static partial class ColorSettings
{
    /// <summary>
    /// Border, gap, swatch, gap, the widest #RRGGBB, gap, border. Measured in the font in use: where no monospace font is installed
    /// (a Linux without one) the fallback is proportional, and the box would change width with the code.
    /// </summary>
    private static double CodeBoxWidth()
    {
        var digit = "0123456789ABCDEF".Max(c => W.TextWidth(c.ToString(), Theme.Mono));
        return Math.Ceiling(2 * Stroke.Thin + 3 * Space.S + IconSize.M + W.TextWidth("#", Theme.Mono) + 6 * digit);
    }

    private static string Hex(Color c) => c.A == 255 ? $"#{c.R:X2}{c.G:X2}{c.B:X2}" : $"#{c.A:X2}{c.R:X2}{c.G:X2}{c.B:X2}";

    /// <summary>[■ #RRGGBB] (the swatch inside the box opens the picker)[−  opacity %  +][↺] plus a contrast note. Opacity is its own 0–100% setting; the stored value is #RRGGBB or #AARRGGBB.</summary>
    /// <param name="withOpacity">false: no opacity box (the color is always opaque); the widget's colors.</param>
    internal static StackPanel Editor(string? value, Color fallback, bool dark, int which, Action<string?> set, bool withOpacity = true)
    {
        var current = Theme.ParseHex(value) ?? fallback;
        var box = new TextBox
        {
            Text = Rgb(current),   // the default shows as real text too, so it can be selected and copied
            PlaceholderText = Rgb(fallback),
            MinWidth = 0,
            Width = CodeBoxWidth(),   // the swatch and any #RRGGBB, with the same gap at both ends
            Padding = new Thickness(Space.S, Theme.InputPad, Space.S, Theme.InputPad),
            FontFamily = Theme.Mono
        };
        var opacity = W.Stepper(new NumericUpDown
        {
            Minimum = 0,
            Maximum = 100,
            Increment = 5,
            TextConverter = Percent.Instance,   // shown as 100%; typed with or without the %
            Value = (decimal)Math.Round(current.A / 255.0 * 100)
        }, "100%");
        ToolTip.SetTip(opacity, "Opacity, 0 to 100 %");
        var defaultPct = (int)Math.Round(fallback.A / 255.0 * 100);

        void Commit()
        {
            var t = (box.Text ?? "").Trim();
            var rgb = t == "" ? null : Theme.ParseHex(t.StartsWith('#') ? t : "#" + t);
            if (t != "" && rgb == null)
            {
                box.Text = Rgb(current);
                return;
            }   // invalid hex: put the old value back
            var pct = (int)Math.Clamp(opacity.Value ?? defaultPct, 0, 100);
            if (rgb == null && pct == defaultPct)
            {
                if (value != null)
                {
                    set(null);
                }
                else
                {
                    box.Text = Rgb(current);
                }

                return;
            }

            if (value == null && rgb is { } same && Rgb(same) == Rgb(fallback) && pct == defaultPct)
            {
                return;
            }   // the default shown as text, unchanged: nothing to save
            var c = rgb ?? fallback;
            var next = Hex(Color.FromArgb((byte)Math.Round(pct * 2.55), c.R, c.G, c.B));
            if (next != value)
            {
                set(next);
            }
        }
        box.LostFocus += (_, _) => Commit();
        box.KeyDown += (_, e) => { if (e.Key == Avalonia.Input.Key.Enter) { Commit(); } };
        opacity.ValueChanged += (_, e) => { if (e.NewValue is { } v && (int)v != (int)Math.Round(current.A / 255.0 * 100)) { Commit(); } };

        var view = new ColorView
        {
            Color = Color.FromRgb(current.R, current.G, current.B),
            IsAlphaVisible = false,
            IsAlphaEnabled = false,
            IsColorSpectrumVisible = true,
            IsComponentTextInputVisible = false,
            IsHexInputVisible = false   // the code is in the box above the picker
        }.With(OklchTab.Add);   // the same tabs as a chart palette color's picker
        var swatches = new WrapPanel
        {
            Width = SwatchesWidth,
            Margin = new Thickness(0, Space.M, 0, 0)
        };
        foreach (var (name, hex) in Theme.Swatches)
        {
            var sc = Color.Parse(hex);
            var sw = new Button
            {
                Width = Sizes.Swatch,
                Height = Sizes.Swatch,
                Margin = new Thickness(0, 0, Space.S, Space.S),
                Padding = new Thickness(0),
                Background = new SolidColorBrush(sc),
                CornerRadius = new CornerRadius(Radius.M)
            }.KeepFill();
            ToolTip.SetTip(sw, $"{name} {Rgb(sc)}");
            sw.Click += (_, _) => view.Color = sc;
            swatches.Children.Add(sw);
        }
        var flyout = new Flyout { Content = new StackPanel { Children = { view, swatches } } };
        PickerEscape.Add(flyout, view);   // Esc: back to the color it had, nothing saved
        flyout.Closed += (_, _) =>
        {
            box.Text = Rgb(view.Color);
            Commit();
        };   // committed on close: each change rebuilds the page, which would close the picker
        var preview = new Button
        {
            Width = IconSize.M,
            Height = IconSize.M,
            MinHeight = 0,
            MinWidth = 0,
            Margin = new Thickness(Space.S, 0, 0, 0),   // the box's padding is around the text only: the swatch takes its own gap
            VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center,
            Padding = new Thickness(0),
            CornerRadius = new CornerRadius(Radius.M),
            BorderThickness = new Thickness(Stroke.Thin),
            Background = new SolidColorBrush(current),
            Flyout = flyout
        }
            .Themed(Avalonia.Controls.Primitives.TemplatedControl.BorderBrushProperty, BorderKey).KeepFill();   // shows the color, hovered or not
        ToolTip.SetTip(preview, "Pick a color");
        box.InnerLeftContent = preview;   // [■ #RRGGBB]
        var reset = IconBtn("arrow_reset", "Reset to default", () => set(null));
        reset.IsEnabled = value != null;

        var sp = new StackPanel
        {
            Spacing = Space.XS,
            Children = { withOpacity ? Row(box, opacity, reset) : Row(box, reset) }
        };
        if ((which < Status || value != null) && Note(current, dark, which) is { } note)   // a status or highlight color is warned about only once it is set: the app's own are not the user's to fix
        {
            sp.Children.Add(Txt(note, TextSize.Description, false, Muted));
        }

        return sp;
    }

    /// <summary>
    /// The opacity box's text: a whole number and %, read back with or without the %. NumericUpDown calls Convert for text to number and
    /// ConvertBack for number to text, so both go by what they are given.
    /// </summary>
    private sealed class Percent : Avalonia.Data.Converters.IValueConverter
    {
        public static readonly Percent Instance = new();

        public object? Convert(object? value, Type targetType, object? parameter, System.Globalization.CultureInfo culture) => Either(value, culture);

        public object? ConvertBack(object? value, Type targetType, object? parameter, System.Globalization.CultureInfo culture) => Either(value, culture);

        private static object? Either(object? value, System.Globalization.CultureInfo culture) => value switch
        {
            decimal d => Math.Round(d).ToString("0", culture) + "%",
            string t => decimal.TryParse(t.Trim().TrimEnd('%').Trim(), System.Globalization.NumberStyles.Number, culture, out var n) ? n : null,
            _ => null
        };
    }
}
