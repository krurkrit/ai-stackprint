// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>
/// Appearance › Colors › Chart colors: the palette of each theme (click a color to change or remove it, + to add the next one), the next
/// generated colors (click one for its code or to add it to the palette), each theme's hue wheel, and how colors are generated
/// (<see cref="Models.ChartColors"/>, the mode's own values only).
/// </summary>
internal static partial class ChartPaletteSettings
{
    /// <summary>Generated colors shown after the palette (charts take as many as they need).</summary>
    private const int Shown = 12;

    public static Control Build(Settings st, Action<Action> change)
    {
        var g = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions($"{Widths.Label},*,*"),
            RowSpacing = Space.L,
            ColumnSpacing = Space.XL
        };
        void Add(string label, Func<bool, Control> cell)
        {
            g.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            var row = g.RowDefinitions.Count - 1;
            var l = Txt(label, TextSize.Body, false, Muted);   // what each row is: Help(), behind the ⓘ
            Grid.SetRow(l, row);
            g.Children.Add(l);
            for (var t = 0; t < 2; t++)
            {
                var c = ThemeColumns.Scope(t == 1, cell(t == 1));
                Grid.SetRow(c, row);
                Grid.SetColumn(c, t + 1);
                g.Children.Add(c);
            }
        }

        g.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
        g.Children.Add(ThemeColumns.Scope(false, Txt("Light theme", TextSize.Small, true)).With(t => Grid.SetColumn(t, 1)));
        g.Children.Add(ThemeColumns.Scope(true, Txt("Dark theme", TextSize.Small, true)).With(t => Grid.SetColumn(t, 2)));
        Add("Palette", dark => Palette(st, dark, change));
        Add("Generated colors", dark => Generated(st, dark, change));
        Add("Hue wheel", dark => Wheel(st, dark, change));
        ThemeColumns.Backdrops(g);
        return new StackPanel { Spacing = Space.L, Children = { g, Generator(st, change) } };
    }

    /// <summary>What each row is and does (the ⓘ beside the Chart colors title).</summary>
    public static Control Help() => HeaderHelp.Panel("Chart colors",
    [
        ("Palette", "Series take these in order, slot 1 first. Click a color to change or remove it (the OKLCH tab changes lightness or chroma and keeps the hue), or paste a code (#RRGGBB, oklch(…)) into the box on top; + adds the next one. Beside the picker: the color before and now, and the generated colors and hue wheel as they would be with it."),
        ("Generated colors", $"What a chart gets past the palette, by the formula below, as many as it needs; the next {Shown} show. Click one for its code and to add it to the palette."),
        ("Hue wheel", "Each slot at its hue, 0° at the top. Slot 1, which the formula starts from, is ringed; later rounds sit further in. Click a dot for its code.")
    ]);

    private static ThemeColors Of(Settings st, bool dark) => dark ? st.Dark : st.Light;

    /// <summary>Saves a theme's palette (the setting holds it once it is changed).</summary>
    private static void Save(Settings st, bool dark, Action<Action> change, IEnumerable<Color> colors) =>
        change(() => Of(st, dark).Chart = [.. colors.Select(Rgb)]);

    /// <summary>The palette's swatches, then +. The palette keeps at least one color: the generated ones start from it.</summary>
    private static Control Palette(Settings st, bool dark, Action<Action> change)
    {
        var colors = Theme.ChartPalette(dark, Of(st, dark)).ToList();
        var wrap = new WrapPanel();
        for (var i = 0; i < colors.Count; i++)
        {
            var at = i;
            var view = Picker(colors[at]);
            var saved = false;   // the rebuilt page closes the picker: a color saved already is not saved again
            Flyout? flyout = null;
            Button? swatch = null;
            async Task Remove()
            {
                if (TopLevel.GetTopLevel(swatch) is not Window owner)
                {
                    return;
                }

                saved = true;   // the pick is dropped: the dialog closes the picker
                flyout!.Hide();
                var theme = dark ? "dark" : "light";
                if (await Dialogs.Confirm(owner, "Remove color", $"Remove slot {at + 1} ({Rgb(colors[at])}) from the {theme} theme's palette? The colors after it move up one slot.", "Remove", danger: true))
                {
                    Save(st, dark, change, colors.Where((_, n) => n != at));
                    return;
                }

                saved = false;
                view.Color = colors[at];   // kept as it was: the picker opens on it again
            }

            var remove = DangerBtn("Remove", () => _ = Remove(), "delete").With(b => b.IsEnabled = colors.Count > 1);
            var code = CodeBox(view, c =>
            {
                saved = true;
                Save(st, dark, change, colors.Select((old, n) => n == at ? c : old));
            });
            flyout = PickerFlyout(new StackPanel { Spacing = Space.M, Children = { code, view, remove } }, Preview(st, colors, at, colors[at], view));
            PickerEscape.Add(flyout, view);   // Esc: back to the color it had, nothing saved
            flyout.Closed += (_, _) =>
            {
                var picked = Color.FromRgb(view.Color.R, view.Color.G, view.Color.B);
                if (!saved && picked != colors[at])
                {
                    Save(st, dark, change, colors.Select((c, n) => n == at ? picked : c));
                }
            };   // committed on close: each change rebuilds the page, which would close the picker
            swatch = Swatch(colors[at], $"Slot {at + 1} · {Rgb(colors[at])}", flyout);
            wrap.Children.Add(swatch);
        }

        var add = Picker(Theme.NextColor(dark, st));   // the color the next slot gets now (with "Other in gray", a golden-angle one)
        var plus = new Button
        {
            Content = Icon("add", IconSize.S),
            Width = Sizes.Swatch,
            Height = Sizes.Swatch,
            MinHeight = 0,
            MinWidth = 0,
            Padding = new Thickness(0),
            Margin = new Thickness(0, 0, Space.S, Space.S),
            HorizontalContentAlignment = HorizontalAlignment.Center,
            VerticalContentAlignment = VerticalAlignment.Center,
            CornerRadius = new CornerRadius(Radius.M),
            Flyout = PickerFlyout(new StackPanel
            {
                Spacing = Space.M,
                Children =
                {
                    CodeBox(add, c => Save(st, dark, change, [.. colors, c])), add,
                    Btn("Add", () => Save(st, dark, change, [.. colors, Color.FromRgb(add.Color.R, add.Color.G, add.Color.B)]), true, "add")
                }
            }, Preview(st, colors, colors.Count, null, add))
        };
        PickerEscape.Add((Flyout)plus.Flyout, add);
        ToolTip.SetTip(plus, "Add a color");
        wrap.Children.Add(plus);
        return wrap;
    }

    /// <summary>
    /// The next <see cref="Shown"/> colors charts get after the palette in this theme as applied (<see cref="Theme.Chart"/>), each a button for
    /// its code and to add it to the palette; with "Other in gray", that note instead.
    /// </summary>
    private static Control Generated(Settings st, bool dark, Action<Action> change)
    {
        var palette = Theme.ChartPalette(dark, Of(st, dark));
        var count = palette.Length;
        if (W.ChartSlots <= count)
        {
            return Txt("Other, in gray", TextSize.Small, false, Muted).With(t => t.VerticalAlignment = VerticalAlignment.Center);
        }

        var wrap = new WrapPanel();
        for (var slot = count + 1; slot <= Math.Min(W.ChartSlots, count + Shown); slot++)
        {
            var c = Theme.Chart(dark, slot);
            wrap.Children.Add(Swatch(c, $"Slot {slot} · {Rgb(c)}", new Flyout { Content = Details(c, () => Save(st, dark, change, [.. palette, c]), count + 1) }));
        }

        return wrap;
    }

    /// <summary>The theme's slots shown above (palette and generated) on a hue wheel.</summary>
    private static Control Wheel(Settings st, bool dark, Action<Action> change)
    {
        var palette = Theme.ChartPalette(dark, Of(st, dark));
        var count = palette.Length;
        var shown = Math.Min(W.ChartSlots, count + Shown);   // as the row above: a shorter palette in gray mode shows only its padding
        var colors = Enumerable.Range(1, shown).Select(s => Theme.Chart(dark, s)).ToList();
        // a dot opens the same pop-up as a generated color (one past the palette can be added to it)
        Control Dot(int i, Color c) => Details(c, i < count ? null : () => Save(st, dark, change, [.. palette, c]), count + 1);
        return HueWheel.Build(colors, count, st.ChartColors, Dot).With(w => w.HorizontalAlignment = HorizontalAlignment.Center);   // in the middle of its theme's card
    }

    /// <summary>A color: a button that opens <paramref name="flyout"/>.</summary>
    private static Button Swatch(Color c, string tip, Flyout flyout)
    {
        var s = new Button
        {
            Background = new SolidColorBrush(c),
            CornerRadius = new CornerRadius(Radius.M),
            Padding = new Thickness(0),
            MinHeight = 0,
            MinWidth = 0,
            Flyout = flyout,
            Width = Sizes.Swatch,
            Height = Sizes.Swatch,
            Margin = new Thickness(0, 0, Space.S, Space.S)
        }.KeepFill();
        ToolTip.SetTip(s, tip);
        return s;
    }

}
