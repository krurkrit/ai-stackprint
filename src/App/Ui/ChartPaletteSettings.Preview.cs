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
    /// <summary>The class of a palette color's pop-up: wider than Fluent's pop-ups, for the picker and the preview side by side.</summary>
    public const string PickerPresenter = "palette-picker";

    /// <summary>
    /// The picker (code box, picker, buttons) and its preview side by side, in a pop-up wide enough for both.
    /// </summary>
    private static Flyout PickerFlyout(Control picker, Control preview)
    {
        var g = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,Auto"), ColumnSpacing = Space.XXL };
        Grid.SetColumn(preview, 1);
        g.Children.Add(picker);
        g.Children.Add(preview);
        var flyout = new Flyout { Content = g };
        flyout.FlyoutPresenterClasses.Add(PickerPresenter);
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
            Children = { top, Txt("Generated colors", TextSize.Small, false, Muted), next, wheel }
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
                next.Children.Add(Txt("Other, in gray", TextSize.Small, false, Muted));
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
        Children = { Txt(label, TextSize.Small, false, Muted), c }
    };
}
