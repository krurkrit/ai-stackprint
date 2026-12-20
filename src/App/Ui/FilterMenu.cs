// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;

namespace AiStackprint.Ui;

/// <summary>
/// A filter as a drop-down button: its menu has a check box per value with a muted count; the set of off values holds the unchecked values (empty = all).
/// While some are unchecked, the button has the accent border (the page lists what is on below its tool bar).
/// </summary>
internal sealed class FilterMenu : Button
{
    private readonly HashSet<string> _off;

    protected override Type StyleKeyOverride => typeof(Button);   // styled as a button

    /// <param name="opts">The values offered now, read each time the menu opens (the counts follow the search and the other filters; a count below 0 is not shown).</param>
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
                var cb = new CheckBox { Content = count < 0 ? W.Txt(text, TextSize.Body) : W.Counted(W.Txt(text, TextSize.Body), count), IsChecked = !_off.Contains(value) };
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
