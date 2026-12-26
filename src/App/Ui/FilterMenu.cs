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
    /// <param name="note">What is said beside a value instead of its count (its cost).</param>
    /// <param name="selectAll">A first row that ticks every value; unticked, only the first one stays on.</param>
    public FilterMenu(string label, Func<IReadOnlyList<(string Label, string Value, int Count)>> opts, HashSet<string> off, Action changed, Func<string, string>? note = null, bool selectAll = false)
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
            var boxes = new List<CheckBox>();
            var every = selectAll && now.Count > 1 ? new CheckBox { Content = W.Txt(T.Get("filter.selectAll"), TextSize.Body), IsChecked = now.All(o => !_off.Contains(o.Value)) } : null;
            var setting = false;   // the boxes follow each other: only the one clicked reports a change
            if (every != null)
            {
                every.IsCheckedChanged += (_, _) =>
                {
                    if (setting)
                    {
                        return;
                    }

                    _off.ExceptWith(now.Select(o => o.Value));
                    if (every.IsChecked != true)
                    {
                        _off.UnionWith(now.Skip(1).Select(o => o.Value));
                    }

                    setting = true;
                    for (var i = 0; i < boxes.Count; i++)
                    {
                        boxes[i].IsChecked = !_off.Contains(now[i].Value);
                    }

                    setting = false;
                    changed();
                };
                list.Children.Add(Line(every));
            }

            foreach (var (text, value, count) in now)
            {
                var name = W.Txt(text, TextSize.Body);
                var cb = new CheckBox { Content = note != null ? W.Row(name, W.Txt(note(value), TextSize.Badge, false, W.Muted)) : count < 0 ? name : W.Counted(name, count), IsChecked = !_off.Contains(value) };
                boxes.Add(cb);
                cb.IsCheckedChanged += (_, _) =>
                {
                    if (setting)
                    {
                        return;
                    }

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

                    if (every != null)
                    {
                        setting = true;
                        every.IsChecked = now.All(o => !_off.Contains(o.Value));
                        setting = false;
                    }

                    changed();
                };
                list.Children.Add(Line(cb));
            }
        };
        Update(0);
    }

    /// <summary>A row of the menu, lit under the pointer.</summary>
    private static Border Line(CheckBox box)
    {
        box.HorizontalAlignment = HorizontalAlignment.Stretch;
        var row = new Border
        {
            Child = box,
            Padding = new Thickness(Space.L, 0),   // the box where a drop-down's item text starts
            CornerRadius = new CornerRadius(Radius.M),
            Background = Avalonia.Media.Brushes.Transparent
        };
        row.Hover();
        return row;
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
