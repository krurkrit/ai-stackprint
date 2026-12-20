// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;
using AiStackprint.Ui;

using Avalonia.Controls;
using Avalonia.Headless.XUnit;

using Xunit;

namespace AiStackprint.App.Tests;

/// <summary>Settings › Appearance › Colors, with some status and highlight colors set.</summary>
public sealed partial class ScreenshotTests
{
    [AvaloniaFact]
    public void Appearance_colors_screenshots()
    {
        Assert.SkipUnless(_out != null, "Set STACKPRINT_SHOTS to a folder to write screenshots.");
        foreach (var theme in _themes)
        {
            Style(theme);
            var st = SettingsStore.Defaults();
            st.Light.ErrorText = "#B0B0B0";
            st.Light.Danger = "#A4262C";
            st.Light.NewLine = "#66FF8C00";
            var w = new Window { Width = 1180, Height = 1500 };
            w.Content = new ScrollViewer { Content = new Border { Padding = new Avalonia.Thickness(Space.Page), Child = ColorSettings.Build(st, change => change()) }.Themed(Border.BackgroundProperty, W.MainKey) };
            w.Show();
            Ui.WaitUntil(() => Ui.Texts(w).Contains("Highlights"));
            Shot(w, $"appearance-colors-{theme.ToLowerInvariant()}");
            w.Close();
        }
    }
}
