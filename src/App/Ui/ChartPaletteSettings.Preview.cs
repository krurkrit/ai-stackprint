// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using AiStackprint.Services;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>The preview beside a palette color's picker: what the palette and the colors after it would be with the color being picked.</summary>
internal static partial class ChartPaletteSettings
{
    /// <summary>
    /// The picker (code box and picker) and its preview side by side, and under both the action (Remove, or Add for +) at the right end,
    /// in a dialog card with its shadow, like an ⓘ pop-up (<see cref="InfoFlyout"/>).
    /// </summary>
    private static Flyout PickerFlyout(Control picker, Control preview, Button action)
    {
        var g = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("Auto,Auto"),
            RowDefinitions = new RowDefinitions("Auto,Auto"),
            ColumnSpacing = Space.XXL,
            RowSpacing = Space.XL
        };
        Grid.SetColumn(preview, 1);
        action.HorizontalAlignment = HorizontalAlignment.Right;   // buttons sit at the right end of the pop-up
        Grid.SetRow(action, 1);
        Grid.SetColumnSpan(action, 2);
        g.Children.Add(picker);
        g.Children.Add(preview);
        g.Children.Add(action);
        var flyout = new Flyout
        {
            Content = Dialogs.Card(g),
            Placement = PlacementMode.BottomEdgeAlignedLeft,
            // the card has room around it for its shadow: moved by that room, the card itself sits just below the swatch and level with it
            HorizontalOffset = -Sizes.ShadowRoom,
            VerticalOffset = Space.XS - Sizes.ShadowRoom
        };
        flyout.FlyoutPresenterClasses.Add(InfoFlyout.PresenterClass);   // no fill, border or padding of its own: only the card shows
        return flyout;
    }

    /// <summary>
    /// The color before (<paramref name="before"/>; none for +) and the one picked; then, with the picked one in the palette as slot
    /// <paramref name="at"/> + 1, the next generated colors by the mode set and the hue wheel, the picked slot ringed. Drawn when first shown
    /// and again as the picker moves.
    /// </summary>
    private static Control Preview(Settings st, IReadOnlyList<Color> palette, int at, Color? before, ColorView view)
    {
        var now = Chip(view.Color);
        var top = new StackPanel { Orientation = Orientation.Horizontal, Spacing = Space.XL };
        if (before is { } b)
        {
            top.Children.Add(Labeled("Before", Chip(b)));
        }

        top.Children.Add(Labeled(before == null ? "New" : "Now", now));
        var next = new WrapPanel { MaxWidth = HueWheel.Size };
        var wheel = new Border();
        var panel = new StackPanel
        {
            Spacing = Space.M,
            Width = HueWheel.Size,
            Children = { top, Txt("Generated colors", TextSize.Description, false, Muted), next, wheel }
        };

        void Draw()
        {
            var c = Color.FromRgb(view.Color.R, view.Color.G, view.Color.B);
            now.Background = new SolidColorBrush(c);
            List<Color> mine = at < palette.Count ? [.. palette.Select((old, n) => n == at ? c : old)] : [.. palette, c];
            var slots = PaletteGenerator.Slots([.. mine.Select(m => m.ToUInt32())], st.ChartColors, mine.Count + Shown).Select(Color.FromUInt32).ToList();
            next.Children.Clear();
            for (var i = mine.Count; i < slots.Count; i++)
            {
                next.Children.Add(Chip(slots[i]).With(s =>
                {
                    s.Margin = new Thickness(0, 0, Space.S, Space.S);
                    ToolTip.SetTip(s, $"Slot {i + 1} · {Rgb(slots[i])}");
                }));
            }

            if (next.Children.Count == 0)
            {
                next.Children.Add(Txt("Other, in gray", TextSize.Description, false, Muted));
            }

            wheel.Child = HueWheel.Build(slots, mine.Count, st.ChartColors, null, at);
        }

        var drawn = false;
        var pending = false;
        panel.AttachedToVisualTree += (_, _) =>
        {
            if (!drawn)
            {
                drawn = true;
                Draw();
            }
        };   // only once the pop-up opens: a page has a picker per palette color
        view.ColorChanged += (_, _) =>
        {
            if (!drawn || pending)
            {
                return;
            }

            pending = true;
            Dispatcher.UIThread.Post(() =>
            {
                pending = false;
                Draw();
            }, DispatcherPriority.Background);   // one redraw for a run of moves while dragging
        };
        return panel;
    }

    private static Border Chip(Color c) => new()
    {
        Width = Sizes.Swatch,
        Height = Sizes.Swatch,
        CornerRadius = new CornerRadius(Radius.M),
        Background = new SolidColorBrush(c)
    };

    private static StackPanel Labeled(string label, Control c) => new()
    {
        Spacing = Space.XS,
        Children = { Txt(label, TextSize.Description, false, Muted), c }
    };
}
