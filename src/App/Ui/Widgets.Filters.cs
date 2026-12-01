// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Styling;

namespace AiStackprint.Ui;

/// <summary>
/// A filter as a drop-down button: its menu has a check box per value with a muted count; the set of off values holds the unchecked values (empty = all).
/// While some are unchecked, the button has the accent border (the page lists what is on below its tool bar).
/// </summary>
internal sealed class FilterMenu : Button
{
    private readonly HashSet<string> _off;

    protected override Type StyleKeyOverride => typeof(Button);   // styled as a button

    /// <param name="opts">The values offered now, read each time the menu opens (the counts follow the search and the other filters).</param>
    public FilterMenu(string label, Func<IReadOnlyList<(string Label, string Value, int Count)>> opts, HashSet<string> off, Action changed)
    {
        _off = off;
        // a plain text block takes the button's text color, so it follows the hover color (W.Txt has a fixed one)
        Content = W.Row(new TextBlock { Text = label, VerticalAlignment = VerticalAlignment.Center }, W.Icon("chevron_down", IconSize.XS).With(i => i.Opacity = .7));   // the button's text color, quieter (it follows the hover colors)
        // Looks like a drop-down: card background, the text where a drop-down's sits, the arrow as far from the right edge, the accent border under the pointer
        this.Themed(BackgroundProperty, W.Surface);
        W.InputHover(this);
        MinHeight = AiStackprint.Ui.Theme.InputHeight;   // (Button.Theme is the control theme)
        Padding = new Thickness(Space.L, 0, Space.L + Space.XXS, 0);
        VerticalContentAlignment = VerticalAlignment.Center;
        // The menu looks like a drop-down's list: a small inner padding, rows one input tall with no gap, each lit under the pointer, at least as wide as the button
        var list = new StackPanel();
        var menu = new ListFlyout { Content = list, Placement = PlacementMode.BottomEdgeAlignedLeft };
        menu.FlyoutPresenterClasses.Add(PresenterClass);
        Flyout = menu;
        menu.Opening += (_, _) =>
        {
            var now = opts();
            list.MinWidth = Math.Max(0, Bounds.Width - (2 * (Space.XS + Stroke.Thin)));   // (not laid out yet: no minimum)
            list.Children.Clear();
            foreach (var (text, value, count) in now)
            {
                var cb = new CheckBox { Content = W.Counted(W.Txt(text, TextSize.Body), count), IsChecked = !_off.Contains(value) };
                cb.IsCheckedChanged += (_, _) =>
                {
                    if (cb.IsChecked == true)
                    {
                        _off.Remove(value);
                    }
                    else if (now.Count(o => !_off.Contains(o.Value)) <= 1)
                    {
                        cb.IsChecked = true;   // the last one on stays on: none would hide everything
                        return;
                    }
                    else
                    {
                        _off.Add(value);
                    }

                    changed();
                };
                cb.HorizontalAlignment = HorizontalAlignment.Stretch;
                var row = new Border
                {
                    Child = cb,
                    Padding = new Thickness(Space.L, 0),   // the box where a drop-down's item text starts
                    CornerRadius = new CornerRadius(Radius.M),
                    Background = Avalonia.Media.Brushes.Transparent
                };
                row.Hover();
                list.Children.Add(row);
            }
        };
        Update(0);
    }

    /// <summary>The class of the menu's presenter: <see cref="Theme"/> gives it a drop-down list's inner padding.</summary>
    public const string PresenterClass = "filter-menu";

    /// <summary>The page was left: closes the menu and lets go of its popup, which would otherwise keep pointing at this button (and so at the old page).</summary>
    public void Release()
    {
        if (Flyout is ListFlyout m)
        {
            m.Release();
        }

        Flyout = null;
    }

    private sealed class ListFlyout : Flyout
    {
        public void Release()
        {
            Hide();
            Content = null;
            Popup.Child = null;
            Popup.PlacementTarget = null;
        }
    }

    /// <summary>The accent border while some of the <paramref name="offered"/> values are off.</summary>
    public void Update(int offered) => this.Themed(BorderBrushProperty, _off.Count > 0 && offered > 0 ? W.Accent : W.BorderKey);
}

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
            Avalonia.Automation.AutomationProperties.SetName(b, label + (on ? " (on)" : ""));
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
