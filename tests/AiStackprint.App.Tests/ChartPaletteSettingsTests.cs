// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using AiStackprint.Services;
using AiStackprint.Ui;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.VisualTree;

using Xunit;

namespace AiStackprint.App.Tests;

/// <summary>Settings › Appearance › Chart colors: each theme's palette (change, remove, add), the generated colors and the mode's own values.</summary>
public sealed class ChartPaletteSettingsTests
{
    private static Button Inside(Button owner, string text) =>
        ((Control)((Flyout)owner.Flyout!).Content!).GetLogicalDescendants().OfType<Button>().First(b => Says(b, text));

    /// <summary>A button's label: its text, or the text beside its icon.</summary>
    private static bool Says(Button b, string text) => b.Content as string == text || b.GetLogicalDescendants().OfType<TextBlock>().Any(t => t.Text == text);

    private static IEnumerable<Button> Tipped(Window w) =>
        w.GetVisualDescendants().OfType<Button>().Where(c => ToolTip.GetTip(c) is string s && s.StartsWith("Slot ", StringComparison.Ordinal));

    /// <summary>The swatches (palette and generated), not the dots on the hue wheels.</summary>
    private static List<Control> Slots(Window w) => [.. Tipped(w).Where(b => b.FindAncestorOfType<Canvas>() == null)];

    /// <summary>The dots on the hue wheels.</summary>
    private static List<Button> Dots(Window w) => [.. Tipped(w).Where(b => b.FindAncestorOfType<Canvas>() != null)];

    [AvaloniaFact]
    public void The_defaults_show_eight_colors_a_theme_then_a_phase_shifted_loop_and_the_modes_a_to_z()
    {
        var saved = 0;
        var w = Ui.Show(ChartPaletteSettings.Build(SettingsStore.Defaults(), change => { change(); saved++; }));
        Assert.Equal(2 * (8 + 12), Slots(w).OfType<Button>().Count());   // phase-shifted loop by default: the palette, then the next 12
        Assert.Equal(2, w.GetVisualDescendants().OfType<Button>().Count(b => ToolTip.GetTip(b) as string == "Add a color"));
        Assert.DoesNotContain("Other, in gray", Ui.Texts(w));
        Assert.Equal(
            ["Arc span", "Combined", "Golden angle", "Hue step", "Lightness and chroma ramp", "Other in gray", "Phase-shifted loop"],
            w.GetVisualDescendants().OfType<ComboBox>().Single().Items.OfType<string>());   // A to Z
        Assert.Equal(0, saved);
    }

    [AvaloniaFact]
    public void Removing_a_default_color_asks_first_then_saves_the_other_seven_and_the_last_one_cannot_go()
    {
        var st = SettingsStore.Defaults();
        var w = Ui.Show(ChartPaletteSettings.Build(st, change => change()));
        var first = Slots(w).OfType<Button>().First();
        Window Asked()
        {
            Inside(first, "Remove").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Avalonia.Threading.Dispatcher.UIThread.RunJobs();
            var d = Assert.Single(w.OwnedWindows);   // asks first, in the danger color
            Assert.Contains($"Remove slot 1 ({Theme.LightChart[0].Hex}) from the light theme's palette?", string.Join(" ", Ui.Texts(d)));
            return d;
        }

        Ui.Click(Ui.Button(Asked(), "Cancel"));
        Avalonia.Threading.Dispatcher.UIThread.RunJobs();
        Assert.Null(st.Light.Chart);
        Ui.Click(Ui.Button(Asked(), "Remove"));
        Avalonia.Threading.Dispatcher.UIThread.RunJobs();
        Assert.Equal(7, st.Light.Chart?.Count);
        Assert.Null(st.Dark.Chart);
        Assert.DoesNotContain(Theme.LightChart[0].Hex, st.Light.Chart!);

        st.Light.Chart = ["#112233"];
        w = Ui.Show(ChartPaletteSettings.Build(st, change => change()));
        Assert.False(Inside(Slots(w).OfType<Button>().First(), "Remove").IsEnabled);
    }

    [AvaloniaFact]
    public void A_generator_mode_shows_its_colors_and_only_its_own_values()
    {
        var st = SettingsStore.Defaults();
        st.ChartColors.Mode = ChartColors.GoldenAngle;
        Theme.Appearance(Application.Current!, st);
        try
        {
            var w = Ui.Show(ChartPaletteSettings.Build(st, change => change()));
            var slots = Slots(w).OfType<Button>().ToList();
            Assert.Equal(2 * (8 + 12), slots.Count);   // the palette, then the next 12 generated, in each theme
            Assert.Equal(2, slots.Count(s => ((string)ToolTip.GetTip(s)!).StartsWith("Slot 9 ·", StringComparison.Ordinal)));   // the first generated in each theme
            Assert.Equal(2, slots.Count(s => ((string)ToolTip.GetTip(s)!).StartsWith("Slot 20 ·", StringComparison.Ordinal)));
            Assert.DoesNotContain(slots, s => ((string)ToolTip.GetTip(s)!).StartsWith("Slot 21 ·", StringComparison.Ordinal));
            Assert.Equal(2 * 20, Dots(w).Count);   // each on the hue wheels
            var texts = Ui.Texts(w);
            Assert.Contains("Lightness step", texts);
            Assert.DoesNotContain("End lightness", texts);
            Assert.DoesNotContain("Colors per round", texts);
        }
        finally
        {
            Theme.Appearance(Application.Current!, SettingsStore.Defaults());
        }
    }

    [AvaloniaFact]
    public void A_shorter_palette_in_gray_mode_shows_only_its_padding_and_no_gray_dots()
    {
        var st = SettingsStore.Defaults();
        st.Light.Chart = ["#112233", "#445566", "#778899"];
        st.ChartColors.Mode = ChartColors.Gray;
        Theme.Appearance(Application.Current!, st);
        try
        {
            var w = Ui.Show(ChartPaletteSettings.Build(st, change => change()));
            Assert.Equal(3 + 5 + 8, Slots(w).Count);   // light: 3 and slots 4 to 8 as padding; dark: its 8, nothing past
            Assert.Equal(8 + 8, Dots(w).Count);
        }
        finally
        {
            Theme.Appearance(Application.Current!, SettingsStore.Defaults());
        }
    }

    [AvaloniaFact]
    public void A_generated_color_goes_into_the_palette_as_its_next_slot_and_the_rounds_count_shows_for_range_modes()
    {
        var st = SettingsStore.Defaults();
        st.ChartColors.Mode = ChartColors.PhaseLoop;
        Theme.Appearance(Application.Current!, st);
        try
        {
            var w = Ui.Show(ChartPaletteSettings.Build(st, change => change()));
            Assert.Contains("Colors per round", Ui.Texts(w));
            var third = Slots(w).OfType<Button>().First(s => ((string)ToolTip.GetTip(s)!).StartsWith("Slot 11 ·", StringComparison.Ordinal));   // the light theme's, listed first
            var color = ((string)ToolTip.GetTip(third)!)[^7..];
            var codes = ((Control)((Flyout)third.Flyout!).Content!).GetLogicalDescendants().ToList();
            Assert.Contains(codes.OfType<SelectableTextBlock>(), t => t.Text == color);   // [color] #RRGGBB: the code selectable, no copy button
            Assert.DoesNotContain(codes.OfType<TextBlock>(), t => t.Text?.StartsWith("Slot", StringComparison.Ordinal) == true);   // the slot is in the tooltip
            Assert.DoesNotContain(codes.OfType<TextBlock>(), t => t.Text?.StartsWith("oklch(", StringComparison.Ordinal) == true);
            Assert.Equal(["Add to palette"], codes.OfType<Button>().Select(b => b.Content).OfType<string>());   // text only, no icon
            Inside(third, "Add to palette").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Assert.Equal(9, st.Light.Chart?.Count);
            Assert.Equal(color, st.Light.Chart![8]);
            Assert.Null(st.Dark.Chart);
        }
        finally
        {
            Theme.Appearance(Application.Current!, SettingsStore.Defaults());
        }
    }

    [AvaloniaFact]
    public void A_dot_on_the_hue_wheel_opens_its_code_and_a_generated_one_can_be_added()
    {
        var st = SettingsStore.Defaults();
        st.ChartColors.Mode = ChartColors.PhaseLoop;
        Theme.Appearance(Application.Current!, st);
        try
        {
            var w = Ui.Show(ChartPaletteSettings.Build(st, change => change()));
            var first = Dots(w).First(d => ((string)ToolTip.GetTip(d)!).StartsWith("Slot 1 ·", StringComparison.Ordinal));
            var texts = ((Control)((Flyout)first.Flyout!).Content!).GetLogicalDescendants().ToList();
            Assert.Contains(texts.OfType<TextBlock>(), t => t.Text == ((string)ToolTip.GetTip(first)!)[^7..]);
            Assert.Empty(texts.OfType<Button>());   // already in the palette: nothing to add, and no copy button

            var generated = Dots(w).First(d => ((string)ToolTip.GetTip(d)!).StartsWith("Slot 10 ·", StringComparison.Ordinal));
            ((Control)((Flyout)generated.Flyout!).Content!).GetLogicalDescendants().OfType<Button>()
                .First(b => Says(b, "Add to palette")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Assert.Equal(((string)ToolTip.GetTip(generated)!)[10..17], st.Light.Chart![8]);
        }
        finally
        {
            Theme.Appearance(Application.Current!, SettingsStore.Defaults());
        }
    }

    [AvaloniaFact]
    public void A_palette_color_opened_and_closed_untouched_saves_nothing()
    {
        var st = SettingsStore.Defaults();
        var changes = 0;
        var w = Ui.Show(ChartPaletteSettings.Build(st, a =>
        {
            changes++;
            a();
        }));
        var swatch = (Button)Slots(w)[0];
        swatch.Flyout!.ShowAt(swatch);
        Avalonia.Threading.Dispatcher.UIThread.RunJobs();
        Assert.Single(((Control)((Flyout)swatch.Flyout).Content!).GetLogicalDescendants().OfType<ColorView>());
        swatch.Flyout.Hide();
        Avalonia.Threading.Dispatcher.UIThread.RunJobs();

        Assert.Equal(0, changes);   // the picker gives back the very color it was given
        Assert.Null(st.Light.Chart);
    }

    [AvaloniaFact]
    public void Beside_the_picker_the_generated_colors_and_wheel_follow_the_color_picked()
    {
        var st = SettingsStore.Defaults();
        var w = Ui.Show(ChartPaletteSettings.Build(st, a => a()));
        var swatch = (Button)Slots(w)[0];
        swatch.Flyout!.ShowAt(swatch);
        Avalonia.Threading.Dispatcher.UIThread.RunJobs();
        var content = (Control)((Flyout)swatch.Flyout).Content!;
        string[] Next() => [.. content.GetVisualDescendants().OfType<Border>().Select(b => ToolTip.GetTip(b) as string).OfType<string>().Where(s => s.StartsWith("Slot 9 ", StringComparison.Ordinal) || s.StartsWith("Slot 10 ", StringComparison.Ordinal))];
        Assert.Contains("Before", content.GetVisualDescendants().OfType<TextBlock>().Select(b => b.Text));
        var first = Next();

        var picked = Avalonia.Media.Color.FromUInt32(0xFF2E8B57);
        content.GetLogicalDescendants().OfType<ColorView>().Single().Color = picked;   // slot 1: the color the generated ones start from
        Avalonia.Threading.Dispatcher.UIThread.RunJobs();

        var palette = Theme.LightChart.Select(c => Convert.ToUInt32(c.Hex[1..], 16) | 0xFF000000).ToList();
        palette[0] = picked.ToUInt32();
        var expected = PaletteGenerator.Slots(palette, st.ChartColors, 10);
        var after = Next();
        Assert.NotEqual(first, after);
        Assert.Contains(after, s => s.StartsWith($"Slot 9 · {Color(expected[8])}", StringComparison.Ordinal));   // the generated chips
        Assert.Contains(after, s => s.StartsWith($"Slot 10 · {Color(expected[9])}", StringComparison.Ordinal));   // and the wheel's dots
        Assert.Null(st.Light.Chart);   // nothing saved until the picker closes
    }

    [AvaloniaFact]
    public void Esc_closes_a_picker_with_nothing_saved_and_clicking_outside_keeps_the_pick()
    {
        var st = SettingsStore.Defaults();
        var w = Ui.Show(ChartPaletteSettings.Build(st, a => a()));
        var swatch = (Button)Slots(w)[0];
        var flyout = (Flyout)swatch.Flyout!;
        var view = ((Control)flyout.Content!).GetLogicalDescendants().OfType<ColorView>().Single();
        var box = ((Control)flyout.Content!).GetLogicalDescendants().OfType<TextBox>().First();

        flyout.ShowAt(swatch);
        view.Color = Avalonia.Media.Color.Parse("#2E8B57");
        box.RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = Key.Escape });
        Avalonia.Threading.Dispatcher.UIThread.RunJobs();
        Assert.False(flyout.IsOpen);
        Assert.Null(st.Light.Chart);
        Assert.Equal(Avalonia.Media.Color.Parse(Theme.LightChart[0].Hex), view.Color);   // opens again on the color it has

        flyout.ShowAt(swatch);
        view.Color = Avalonia.Media.Color.Parse("#2E8B57");
        flyout.Hide();   // as a click outside it
        Avalonia.Threading.Dispatcher.UIThread.RunJobs();
        Assert.Equal("#2E8B57", st.Light.Chart![0]);
    }

    [AvaloniaFact]
    public void A_code_pasted_into_a_picker_is_saved_at_once_and_the_wheel_shows_it()
    {
        var st = SettingsStore.Defaults();
        Window? w = null;
        void Change(Action a)
        {
            a();
            Theme.Appearance(Application.Current!, st);
            w!.Content = ChartPaletteSettings.Build(st, Change);   // as the page is rebuilt
        }

        try
        {
            w = Ui.Show(ChartPaletteSettings.Build(st, Change));
            var swatch = (Button)Slots(w)[0];
            swatch.Flyout!.ShowAt(swatch);   // the box takes focus only when shown
            var box = ((Control)((Flyout)swatch.Flyout).Content!).GetLogicalDescendants().OfType<TextBox>().Single();
            Assert.Equal(Theme.LightChart[0].Hex, box.Text);
            box.Focus();
            box.Text = "oklch(0.600 0.150 30.0)";   // a paste: the whole code at once
            Avalonia.Threading.Dispatcher.UIThread.RunJobs();
            var pasted = st.Light.Chart![0];
            Assert.Equal(Color(ColorCode.Parse("oklch(0.600 0.150 30.0)")!.Value), pasted);
            Assert.Contains(Dots(w), d => ((string)ToolTip.GetTip(d)!).StartsWith($"Slot 1 · {pasted}", StringComparison.Ordinal));

            var plus = w.GetVisualDescendants().OfType<Button>().First(b => ToolTip.GetTip(b) as string == "Add a color");
            plus.Flyout!.ShowAt(plus);
            var add = ((Control)((Flyout)plus.Flyout).Content!).GetLogicalDescendants().OfType<TextBox>().Single();
            add.Focus();
            add.Text = "#123456";
            Avalonia.Threading.Dispatcher.UIThread.RunJobs();
            Assert.Equal("#123456", st.Light.Chart[^1]);
        }
        finally
        {
            Theme.Appearance(Application.Current!, SettingsStore.Defaults());
        }
    }

    [AvaloniaTheory]
    [InlineData(ChartColors.Ramp)]
    [InlineData(ChartColors.PhaseLoop)]
    [InlineData(ChartColors.GoldenAngle)]
    public void Every_dot_on_the_wheel_is_the_one_a_click_at_its_middle_opens(string mode)
    {
        var st = SettingsStore.Defaults();
        st.ChartColors.Mode = mode;
        Theme.Appearance(Application.Current!, st);
        try
        {
            var w = Ui.Show(ChartPaletteSettings.Build(st, change => change()));
            Assert.NotNull(w.CaptureRenderedFrame());   // hit testing reads the drawn frame: without one, in a long run, every click can land on nothing
            Assert.All(Dots(w), d =>
            {
                var middle = d.TranslatePoint(new Point(d.Bounds.Width / 2, d.Bounds.Height / 2), w)!.Value;
                var top = w.InputHitTest(middle) as Visual;
                var hit = top?.FindAncestorOfType<Button>(includeSelf: true);
                Assert.True(Equals(ToolTip.GetTip(d), hit == null ? null : ToolTip.GetTip(hit)),   // no dot covers another's middle
                    $"{ToolTip.GetTip(d)}: a click at its middle lands on {(hit == null ? top?.GetType().Name ?? "nothing" : ToolTip.GetTip(hit))}");
            });
        }
        finally
        {
            Theme.Appearance(Application.Current!, SettingsStore.Defaults());
        }
    }

    /// <summary>A swatch keeps its color under the pointer; the copy buttons in its pop-up, a swatch's or a wheel dot's, get the normal hover.</summary>
    [AvaloniaFact]
    public void A_swatch_keeps_its_color_under_the_pointer_and_its_pop_ups_buttons_hover_as_usual()
    {
        var st = SettingsStore.Defaults();
        Theme.Appearance(Application.Current!, st);
        var w = Ui.Show(ChartPaletteSettings.Build(st, change => change()));
        Assert.NotNull(w.CaptureRenderedFrame());   // the pointer finds what it is over in the drawn frame
        var swatch = (Button)Slots(w).First(s => ((string)ToolTip.GetTip(s)!).StartsWith("Slot 9 ·", StringComparison.Ordinal));
        w.MouseMove(swatch.TranslatePoint(new Point(swatch.Bounds.Width / 2, swatch.Bounds.Height / 2), w)!.Value);
        Avalonia.Threading.Dispatcher.UIThread.RunJobs();
        var fill = swatch.GetVisualDescendants().OfType<Avalonia.Controls.Presenters.ContentPresenter>().First().Background;
        Assert.True(swatch.IsPointerOver);
        Assert.Equal(((Avalonia.Media.ISolidColorBrush)swatch.Background!).Color, (fill as Avalonia.Media.ISolidColorBrush)?.Color);

        Application.Current!.TryGetResource("ButtonBackgroundPointerOver", Application.Current.ActualThemeVariant, out var normal);
        foreach (var owner in new[] { swatch, Dots(w).First(d => ((string)ToolTip.GetTip(d)!).StartsWith("Slot 9 ·", StringComparison.Ordinal)) })
        {
            owner.Flyout!.ShowAt(owner);
            Avalonia.Threading.Dispatcher.UIThread.RunJobs();
            var copy = ((Control)((Flyout)owner.Flyout).Content!).GetLogicalDescendants().OfType<Button>().Single();   // Add to palette
            Assert.True(copy.TryFindResource("ButtonBackgroundPointerOver", copy.ActualThemeVariant, out var hover));
            Assert.Equal(normal, hover);
            owner.Flyout.Hide();
        }
    }

    private static string Color(uint argb) => $"#{argb & 0xFFFFFF:X6}";
}
