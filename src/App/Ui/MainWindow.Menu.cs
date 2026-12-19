// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>Side menu entries: a button per page (icon and label open, a square icon collapsed), the section lines and the list's scrolling.</summary>
internal partial class MainWindow
{
    /// <summary>Sidebar row: icon + label when open, icon with tooltip when collapsed.</summary>
    private Button NavBtn(string icon, string text, Action a, bool active = false)
    {
        var full = _navOpen;
        var glyph = Icon(icon, IconSize.L);
        var content = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = Space.L,
            Margin = new Thickness(full ? Space.L : 0, 0),
            HorizontalAlignment = full ? HorizontalAlignment.Left : HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Children = { glyph }
        };
        if (full)
        {
            content.Children.Add(new TextBlock
            {
                Text = text,
                VerticalAlignment = VerticalAlignment.Center,
                TextTrimming = TextTrimming.CharacterEllipsis
            });
        }

        var row = new Grid { Children = { content } };   // the pill sits at the row's left edge, outside the content's margin
        var b = new Button
        {
            Content = row,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            MinHeight = Sizes.NavItem,
            Background = Brushes.Transparent,
            BorderThickness = new Thickness(0),
            HorizontalContentAlignment = HorizontalAlignment.Stretch,
            VerticalContentAlignment = VerticalAlignment.Stretch,
            Padding = new Thickness(0),
            FontWeight = MenuWeight,
            FontSize = Size(TextSize.Body * MenuScale)
        };
        if (MenuFont != null)
        {
            b.FontFamily = MenuFont;
        }

        if (active)
        {
            // Fluent: the selection color behind the entry, accent text and icon, and an accent pill at the left
            b.Themed(BackgroundProperty, Selected).Themed(ForegroundProperty, Accent);
            row.Children.Add(new Border
            {
                Width = Stroke.Indicator,
                Height = Sizes.NavIndicator,
                CornerRadius = new CornerRadius(Radius.Pill),
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Center
            }.Themed(Border.BackgroundProperty, Accent));
            b.CornerRadius = new CornerRadius(Radius.L);
            Motion.Glide(b, "nav", text);   // the fill glides from the last page's item
        }
        HoverStyle(b);
        if (!full)
        {
            ToolTip.SetTip(b, text);
            b.Width = Sizes.NavItem;   // collapsed: a square, centered, so the hover and selection fills are square too
            b.HorizontalAlignment = HorizontalAlignment.Center;
        }

        b.Click += (_, _) => a();
        return b;
    }

    /// <summary>Pointer over and pressed: the accent (Rescan) button's rest and hover colors (<see cref="AccentHover"/>).</summary>
    private static void HoverStyle(Button b)
    {
        b.CornerRadius = new CornerRadius(Radius.L);
        AccentHover(b);
    }

    /// <summary>The menu's list. Open: room is kept beside it for the scroll bar, which would lie over the entries. Collapsed there is no room
    /// beside the square icons, so the bar is hidden; the wheel, touch and keys still scroll it.</summary>
    private ScrollViewer NavScroll(Control nav) => _navOpen
        ? ScrollWithGutter(nav)
        : new ScrollViewer
        {
            Content = nav,
            HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled,
            VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Hidden
        };

    private Control Section(string title) => _navOpen
        ? Txt(title, TextSize.Tiny, false, Muted).With(t => t.Margin = new Thickness(Space.L, Space.XL, 0, Space.XS))
        : new Border
        {
            Height = Stroke.Thin,
            Margin = new Thickness(Space.M, Space.L)
        }.Themed(Border.BackgroundProperty, BorderKey);
}
