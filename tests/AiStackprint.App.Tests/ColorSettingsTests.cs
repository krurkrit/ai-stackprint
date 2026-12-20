// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;
using AiStackprint.Ui;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;

using Xunit;

namespace AiStackprint.App.Tests;

/// <summary>Settings › Appearance › Colors: every color shows its value as real text, so it can be selected and copied.</summary>
public sealed class ColorSettingsTests
{
    [AvaloniaFact]
    public void A_default_color_shows_its_hex_as_text_not_only_as_a_placeholder()
    {
        var saved = 0;
        var window = Ui.Show(ColorSettings.Build(SettingsStore.Defaults(), change => { change(); saved++; }));
        var boxes = window.GetVisualDescendants().OfType<TextBox>().Where(t => t.IsEffectivelyVisible && t.FindAncestorOfType<NumericUpDown>() == null).ToList();

        Assert.NotEmpty(boxes);
        Assert.All(boxes, b => Assert.Matches("^#[0-9A-F]{6}$", b.Text ?? ""));
        Assert.Equal(0, saved);   // showing the default writes nothing
        Assert.All(boxes, b => Assert.Equal("Pick a color", ToolTip.GetTip(Assert.IsType<Button>(b.InnerLeftContent))));   // [■ #RRGGBB]: the swatch is inside the box
    }

    [AvaloniaFact]
    public void A_swatch_keeps_its_color_under_the_pointer()
    {
        var window = Ui.Show(ColorSettings.Build(SettingsStore.Defaults(), change => change()));
        var swatch = window.GetVisualDescendants().OfType<Button>().First(b => ToolTip.GetTip(b) as string == "Pick a color");
        var color = Assert.IsType<Avalonia.Media.SolidColorBrush>(swatch.Background).Color;
        Avalonia.Headless.AvaloniaHeadlessPlatform.ForceRenderTimerTick();
        var at = swatch.TranslatePoint(new Avalonia.Point(swatch.Bounds.Width / 2, swatch.Bounds.Height / 2), window) ?? default;
        Avalonia.Headless.HeadlessWindowExtensions.MouseMove(window, at);
        Avalonia.Threading.Dispatcher.UIThread.RunJobs();
        Assert.True(swatch.IsPointerOver);
        var fill = swatch.GetVisualDescendants().OfType<Avalonia.Controls.Presenters.ContentPresenter>().First(p => p.Name == "PART_ContentPresenter");
        Assert.Equal(color, Assert.IsType<Avalonia.Media.SolidColorBrush>(fill.Background).Color);   // not the hover gray
    }

    [AvaloniaFact]
    public void Leaving_a_default_color_unchanged_saves_nothing()
    {
        var saved = 0;
        var window = Ui.Show(ColorSettings.Build(SettingsStore.Defaults(), change => { change(); saved++; }));
        var box = window.GetVisualDescendants().OfType<TextBox>().First(t => t.IsEffectivelyVisible && t.FindAncestorOfType<NumericUpDown>() == null);

        box.RaiseEvent(new Avalonia.Input.KeyEventArgs
        {
            RoutedEvent = Avalonia.Input.InputElement.KeyDownEvent,
            Key = Avalonia.Input.Key.Enter
        });

        Assert.Equal(0, saved);
    }

    [AvaloniaFact]
    public void Opacity_shows_as_a_percent_and_reads_typed_text_with_or_without_the_percent()
    {
        var window = Ui.Show(ColorSettings.Build(SettingsStore.Defaults(), change => change()));
        var opacity = window.GetVisualDescendants().OfType<NumericUpDown>().First(n => n.IsEffectivelyVisible);
        var text = opacity.GetVisualDescendants().OfType<TextBox>().First();

        Assert.Matches("^[0-9]{1,3}%$", text.Text ?? "");   // not empty
        Assert.Equal(opacity.Value + "%", text.Text);
        Assert.Equal("60%", opacity.TextConverter!.ConvertBack(60m, typeof(string), null, System.Globalization.CultureInfo.InvariantCulture));
        Assert.Equal(40m, opacity.TextConverter.Convert("40%", typeof(decimal?), null, System.Globalization.CultureInfo.InvariantCulture));
        Assert.Equal(40m, opacity.TextConverter.Convert(" 40 ", typeof(decimal?), null, System.Globalization.CultureInfo.InvariantCulture));
    }

    [AvaloniaFact]
    public void The_status_and_highlight_rows_are_listed_with_a_preview_each()
    {
        var window = Ui.Show(ColorSettings.Build(SettingsStore.Defaults(), change => change()));
        var texts = Ui.Texts(window);

        foreach (var name in new[] { "Surfaces", "Status", "Highlights", "Success text", "Error mark", "Danger button", "New log lines", "Added lines", "Preview" })
        {
            Assert.Contains(name, texts);
        }

        Assert.Contains("Installed", texts);   // the sample of a status color
        Assert.Contains("Remove", texts);   // the sample of the danger button
        Assert.Contains("+ allow: Read", texts);   // the sample of an added line
    }

    [AvaloniaFact]
    public void A_status_color_set_here_reaches_the_theme_and_reset_colors_puts_it_back()
    {
        var st = SettingsStore.Defaults();
        st.Light.ErrorText = "#112233";
        st.Light.Danger = "#445566";
        st.Light.NewLine = "#80FFAA00";
        st.Light.Added = "#2200FF00";
        Theme.Appearance(Application.Current!, st);
        try
        {
            static Avalonia.Media.Color Of(string key)
            {
                Assert.True(Application.Current!.TryGetResource(key, Avalonia.Styling.ThemeVariant.Light, out var v));
                return ((Avalonia.Media.ISolidColorBrush)v!).Color;
            }

            Assert.Equal(Avalonia.Media.Color.Parse("#112233"), Of(W.ErrorKey));
            Assert.Equal(Avalonia.Media.Color.Parse("#445566"), Of(W.ErrorFill));
            Assert.Equal(Avalonia.Media.Color.Parse("#80FFAA00"), Of(W.HighlightKey));
            Assert.Equal(Avalonia.Media.Color.Parse("#2200FF00"), Of(W.DiffAdded));
            Assert.NotEqual(Of(W.ErrorFill), Of(W.ErrorHover));   // hover and pressed are made from the danger fill

            st.Light.ClearColors();
            Theme.Appearance(Application.Current!, st);
            Assert.Equal(Theme.Statuses(false).ErrorText, Of(W.ErrorKey));
            Assert.Equal(Theme.Statuses(false).Danger, Of(W.ErrorFill));
        }
        finally
        {
            Theme.Appearance(Application.Current!, SettingsStore.Defaults());
        }
    }

    [AvaloniaFact]
    public void A_status_text_below_7_1_to_1_shows_a_hint_and_a_mark_needs_only_3_to_1()
    {
        var st = SettingsStore.Defaults();
        Assert.DoesNotContain(Ui.Texts(Ui.Show(ColorSettings.Build(st, change => change()))), t => t.StartsWith("Contrast ", StringComparison.Ordinal));   // the defaults need no hint
        st.Light.ErrorText = "#B0B0B0";   // pale gray on white: far under 7.1:1
        st.Light.ErrorMark = "#B0B0B0";   // and under 3:1 too
        st.Light.WarningMark = "#767676";   // 4.5:1: enough for a mark, not for text
        var window = Ui.Show(ColorSettings.Build(st, change => change()));
        var texts = Ui.Texts(window);

        Assert.Contains(texts, t => t.StartsWith("Contrast ", StringComparison.Ordinal) && t.EndsWith("below the 7.1:1 minimum", StringComparison.Ordinal));
        Assert.Contains(texts, t => t.StartsWith("Contrast ", StringComparison.Ordinal) && t.EndsWith("below the 3:1 minimum", StringComparison.Ordinal));
        Assert.True(texts.Count(t => t.StartsWith("Contrast ", StringComparison.Ordinal)) == 2, string.Join(" | ", texts.Where(t => t.StartsWith("Contrast ", StringComparison.Ordinal))));   // the warning mark at 4.5:1 shows none
    }

    [AvaloniaFact]
    public void Code_and_terminal_colors_are_picked_per_theme_and_the_default_is_not_saved()
    {
        var st = SettingsStore.Defaults();
        var window = Ui.Show(ColorSettings.Build(st, change => change()));
        Assert.Contains("Code and terminal", Ui.Texts(window));
        var code = window.GetVisualDescendants().OfType<ComboBox>().Where(c => (c.ItemsSource as IEnumerable<string>)?.Contains("Monokai") == true).ToList();
        var terminal = window.GetVisualDescendants().OfType<ComboBox>().Where(c => (c.ItemsSource as IEnumerable<string>)?.Contains("Soft") == true).ToList();
        Assert.Single(code);   // only the dark theme's list has Monokai; the light one has its own sets
        Assert.Equal(2, terminal.Count);

        code[0].SelectedItem = "Monokai";
        terminal[0].SelectedItem = "Soft";
        Assert.Equal(("monokai", "soft"), (st.Dark.CodeTheme, st.Light.TerminalColors));
        Assert.Null(st.Light.CodeTheme);

        window = Ui.Show(ColorSettings.Build(st, change => change()));   // each change rebuilds the page
        code = [.. window.GetVisualDescendants().OfType<ComboBox>().Where(c => (c.ItemsSource as IEnumerable<string>)?.Contains("Monokai") == true)];
        Assert.Equal("Monokai", code[0].SelectedItem);
        code[0].SelectedItem = "Dark+";   // the default again: nothing to save
        Assert.Null(st.Dark.CodeTheme);
    }

    [AvaloniaFact]
    public void The_chosen_code_and_terminal_sets_reach_the_views()
    {
        var st = SettingsStore.Defaults();
        st.Dark.CodeTheme = "monokai";
        st.Light.CodeTheme = "darkPlus";   // a set for the other theme, not in this theme's list: the theme's own default
        st.Dark.TerminalColors = "soft";
        Theme.Appearance(Application.Current!, st);
        try
        {
            Assert.Equal(TextMateSharp.Grammars.ThemeName.Monokai, CodeThemes.Current(true));
            Assert.Equal(TextMateSharp.Grammars.ThemeName.LightPlus, CodeThemes.Current(false));
            Assert.Equal(Avalonia.Media.Color.Parse("#E08A84"), AnsiPalettes.Color(1, true));   // red in the soft dark set
            Assert.Equal(Avalonia.Media.Color.Parse("#CF222E"), AnsiPalettes.Color(1, false));   // the light theme keeps Standard
        }
        finally
        {
            Theme.Appearance(Application.Current!, SettingsStore.Defaults());
        }
    }
}
