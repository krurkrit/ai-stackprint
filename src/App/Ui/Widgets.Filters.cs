// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Styling;

namespace AiStackprint.Ui;

internal static partial class W
{
    /// <summary>Pointer over and pressed like a text box or drop-down: the card background and text as at rest, the accent border.</summary>
    public static void InputHover(Button b)
    {
        var app = Application.Current!;
        foreach (var v in new[] { ThemeVariant.Light, ThemeVariant.Dark })
        {
            var d = new ResourceDictionary();
            foreach (var s in new[] { "PointerOver", "Pressed" })
            {
                if (app.TryGetResource(Surface, v, out var card))
                {
                    d["ButtonBackground" + s] = card;
                }

                if (app.TryGetResource("ButtonForeground", v, out var text))
                {
                    d["ButtonForeground" + s] = text;
                }

                if (app.TryGetResource(Accent, v, out var accent))
                {
                    d["ButtonBorderBrush" + s] = accent;
                }
            }
            b.Resources.ThemeDictionaries[v] = d;
        }
    }

    /// <summary>
    /// Pointer over: the accent (Rescan) button's rest fill and text color; pressed: its hover fill (one step further from the text). Side menu items, drop-downs and Group by use it.
    /// </summary>
    public static void AccentHover(Button b)
    {
        var app = Application.Current!;
        foreach (var v in new[] { ThemeVariant.Light, ThemeVariant.Dark })
        {
            var d = new ResourceDictionary();
            foreach (var (s, from) in new[] { ("PointerOver", ""), ("Pressed", "PointerOver") })
            {
                if (app.TryGetResource("AccentButtonBackground" + from, v, out var bg))
                {
                    d["ButtonBackground" + s] = bg;
                    d["ButtonBorderBrush" + s] = bg;
                }

                if (app.TryGetResource("AccentButtonForeground" + s, v, out var fg))
                {
                    d["ButtonForeground" + s] = fg;
                }
            }
            b.Resources.ThemeDictionaries[v] = d;
        }
    }

    /// <summary>Toggles in one rounded group (like the theme switch): each one is on or off on its own; one that is on is filled with the selection color. The same height as an input.</summary>
    public static Control Toggles(IEnumerable<(string Label, string Value)> opts, ISet<string> on, Action<string> toggle) => Segmented(opts, on.Contains, toggle, false);

    /// <summary>One choice among a few as one rounded group (like the theme switch): the chosen one is filled with the selection color. The same height as an input.</summary>
    public static Control Segmented(IEnumerable<(string Label, string Value)> opts, string current, Action<string> pick) => Segmented(opts, v => v == current, pick, true);

    /// <summary>A chart's switch (<see cref="Segmented(IEnumerable{ValueTuple{string, string}}, string, Action{string})"/>) on the left and its legend after it on the same line; the legend wraps in the room left.</summary>
    public static Control LegendRow(Control legend, Control? left)
    {
        if (left == null)
        {
            return legend;
        }

        var row = new DockPanel();
        left.VerticalAlignment = VerticalAlignment.Center;
        left.Margin = new Thickness(0, 0, Space.XXL, 0);
        DockPanel.SetDock(left, Dock.Left);
        row.Children.Add(left);
        legend.VerticalAlignment = VerticalAlignment.Center;
        row.Children.Add(legend);
        return row;
    }

    /// <param name="glide">One choice: the fill glides to the new one (<see cref="Motion.Glide"/>). Toggles, where several can be on, do not.</param>
    private static Border Segmented(IEnumerable<(string Label, string Value)> opts, Func<string, bool> isOn, Action<string> pick, bool glide)
    {
        var group = new StackPanel { Orientation = Orientation.Horizontal, Spacing = Space.XXS };
        var all = opts.ToList();
        var name = "segmented:" + string.Join("|", all.Select(o => o.Value));
        foreach (var (label, value) in all)
        {
            var on = isOn(value);
            var b = new Button
            {
                Content = label,
                MinHeight = Theme.InputHeight - (2 * (Space.XXS + Stroke.Thin)),
                Padding = new Thickness(Space.L, 0),
                VerticalContentAlignment = VerticalAlignment.Center,
                BorderThickness = new Thickness(0),
                Background = Avalonia.Media.Brushes.Transparent
            };
            if (on)
            {
                b.Themed(Button.BackgroundProperty, Selected).Themed(Button.ForegroundProperty, Accent);
                if (glide)
                {
                    Motion.Glide(b, name, value);
                }
            }

            AccentHover(b);   // under the pointer: like a side menu item
            Avalonia.Automation.AutomationProperties.SetName(b, on ? T.Get("window.on", ("mode", label)) : label);
            b.Click += (_, _) => pick(value);
            group.Children.Add(b);
        }

        return new Border
        {
            Child = group,
            Padding = new Thickness(Space.XXS),
            CornerRadius = new CornerRadius(Radius.M + Space.XXS),
            BorderThickness = new Thickness(Stroke.Thin)
        }
            .Themed(Border.BorderBrushProperty, BorderKey);
    }
}
