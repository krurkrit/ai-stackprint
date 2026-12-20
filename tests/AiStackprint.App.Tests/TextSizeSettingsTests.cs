// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using AiStackprint.Services;
using AiStackprint.Ui;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;

using Xunit;

namespace AiStackprint.App.Tests;

/// <summary>Settings › Appearance › Fonts › Text sizes: one row for each step, a sample drawn at its size, and the size applied to the app.</summary>
public sealed class TextSizeSettingsTests : IDisposable
{
    private readonly FakeHome _home = new();

    public void Dispose()
    {
        Theme.Appearance(Application.Current!, SettingsStore.Defaults());   // the default look again, for the tests after this one
        _home.Dispose();
    }

    private static Window Page(AppState state)
    {
        var x = new Ctx(state, new Window(), _ => { }, () => { }) { Restyle = () => Theme.Appearance(Application.Current!, state.Settings) };
        return Ui.Show(AppearanceSection.Build(x));
    }

    private static TextBlock Sample(Window w, string text) => w.GetVisualDescendants().OfType<TextBlock>().Last(t => t.Text == text);   // the sample comes after a page title of the same word

    [AvaloniaFact]
    public void Each_step_has_a_row_with_a_sample_drawn_at_its_own_size()
    {
        var w = Page(new AppState());
        var texts = Ui.Texts(w);

        foreach (var name in new[] { "Text sizes", "Tiny", "Small", "Subtitle", "Title", "Page title", "Big numbers" })
        {
            Assert.Contains(name, texts);
        }

        Assert.Equal(32, Sample(w, "1.2M").FontSize);   // Display at a 14 px Body
        Assert.Equal(24, Sample(w, "Appearance").FontSize);
        Assert.Equal(10, Sample(w, "30 days · 0 · 500 · 1,000").FontSize);
        Assert.Contains("32 px", texts);
        w.Close();
    }

    [AvaloniaFact]
    public void A_step_set_in_settings_changes_its_sample_and_the_size_the_app_uses()
    {
        var state = new AppState();
        state.Settings.TextSizes["display"] = new TextSizeRule { Mode = FontMode.Set, Value = 40 };
        state.Settings.TextSizes["small"] = new TextSizeRule { Mode = FontMode.Adjust, Value = 3 };
        Theme.Appearance(Application.Current!, state.Settings);
        var w = Page(state);

        Assert.Equal(40, Sample(w, "1.2M").FontSize);
        Assert.Equal(17, Sample(w, "Last scanned 08:41 · 3 findings").FontSize);   // Body 14 + 3
        Assert.Equal(40, W.Size(TextSize.Display));   // views take it from TextSize through W.Size, as before
        Assert.Equal(17, W.Size(TextSize.Small));
        Assert.Equal(17, W.Size(TextSize.Caption));   // Caption and Small are one step
        Assert.Equal(16, W.Size(TextSize.Subtitle));   // a step with no rule is unchanged
        w.Close();
    }

    [AvaloniaFact]
    public void The_steps_follow_body_until_one_is_set()
    {
        var state = new AppState();
        state.Settings.Fonts["body"].Size.Value = 16;
        state.Settings.TextSizes["title"] = new TextSizeRule { Mode = FontMode.Set, Value = 30 };
        Theme.Appearance(Application.Current!, state.Settings);

        Assert.Equal(27.4, W.Size(TextSize.Page));   // 24 at a 14 px Body: 24 × 16 / 14, as before
        Assert.Equal(30, W.Size(TextSize.Title));   // set: its own px, whatever Body is
    }

    [AvaloniaFact]
    public void Picking_a_mode_keeps_the_size_it_has_now_and_the_reset_goes_back_to_the_ratio()
    {
        var state = new AppState();
        var w = Page(state);
        var combo = w.GetVisualDescendants().OfType<ComboBox>().First(c => (c.ItemsSource as IEnumerable<string>)?.Contains("Adjust Body") == true);

        combo.SelectedItem = "Set";
        Avalonia.Threading.Dispatcher.UIThread.RunJobs();
        var rule = Assert.Single(state.Settings.TextSizes).Value;   // the first row, Tiny
        Assert.Equal((FontMode.Set, 10d), (rule.Mode, rule.Value));   // nothing moved by changing the mode

        state.Settings.TextSizes.Clear();
        Assert.Equal(10, TextSteps.Resolve("tiny", state.Settings.TextSizes, 14));
        w.Close();
    }
}
