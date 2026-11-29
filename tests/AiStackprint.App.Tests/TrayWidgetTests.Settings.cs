// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Ui;

using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;

using Xunit;

namespace AiStackprint.App.Tests;

/// <summary>Where the settings are: the tray's in the tray menu's Settings and Settings › Tray, the widget's in its gear.</summary>
public sealed partial class TrayWidgetTests
{
    [AvaloniaFact]
    public void The_tray_menu_settings_have_only_the_tray_switches_and_start_at_login_is_greyed_out_with_the_tray_off()
    {
        var h = Host(tray: true);
        h.OpenTraySettings();
        var w = h.SettingsWindow!;
        Dispatcher();
        var texts = Ui.Texts(w);
        Assert.Contains("Keep running in the tray", texts);
        Assert.Contains("Start at login", texts);
        Assert.DoesNotContain("Always on top", texts);   // the widget's settings are in its gear
        Assert.Null(h.Main);   // setting up the tray does not load the main window
        if (_out != null)
        {
            Directory.CreateDirectory(_out);
            w.CaptureRenderedFrame()?.Save(Path.Combine(_out, "feature-tray-settings.png"), new Avalonia.Media.Imaging.PngBitmapEncoderOptions());
        }

        Sw(w, "Keep running in the tray").IsChecked = false;
        Dispatcher();
        Assert.False(h.S.Settings.TrayEnabled);
        Assert.False(Sw(w, "Start at login").IsEffectivelyEnabled);   // still there, greyed out
        w.Close();
        h.Quit();
    }

    [AvaloniaFact]
    public void Settings_tray_has_the_tray_switches_and_the_alerts()
    {
        var h = Host(tray: false);
        var page = new Window { Width = 900, Height = 1200 };
        page.Content = new ScrollViewer { Content = LimitsView.TraySettingsPage(new Ctx(h.S, page, _ => { }, () => { }) { Limits = h.Limits, Host = h }) };
        page.Show();
        Dispatcher();
        var texts = Ui.Texts(page);
        Assert.Contains("Alerts", texts);
        Assert.False(Sw(page, "Start at login").IsEffectivelyEnabled);   // greyed out while the tray is off
        Sw(page, "Keep running in the tray").IsChecked = true;
        Dispatcher();
        Assert.True(h.S.Settings.TrayEnabled);
        Assert.NotNull(h.Tray);   // applied at once
        Assert.True(Sw(page, "Start at login").IsEffectivelyEnabled);
        Assert.True(Sw(page, "When the weekly window resets").IsEffectivelyEnabled);
        Sw(page, "Send alerts").IsChecked = false;   // the alert rules grey out, and the tray menu has nothing to pause
        Assert.False(Sw(page, "When the weekly window resets").IsEffectivelyEnabled);
        Assert.False(h.Tray.CurrentMenu!.Items.OfType<NativeMenuItem>().Single(i => i.Header?.StartsWith("Pause alerts", StringComparison.Ordinal) == true).IsVisible);
        if (_out != null)
        {
            Directory.CreateDirectory(_out);
            page.CaptureRenderedFrame()?.Save(Path.Combine(_out, "feature-settings-tray.png"), new Avalonia.Media.Imaging.PngBitmapEncoderOptions());
        }

        page.Close();
        h.Quit();
    }

    [AvaloniaFact]
    public void The_widget_gear_has_only_the_widget_settings()
    {
        var h = Host();
        h.ShowWidget(true);
        Dispatcher();
        h.Widget!.OpenSettings();
        Dispatcher();
        var texts = Ui.Texts((Control)h.Widget.SettingsFlyout!.Content!);
        Assert.Contains("Always on top", texts);
        Assert.Contains("Opacity", texts);
        Assert.Contains("Claude Code", texts);
        Assert.DoesNotContain("Keep running in the tray", texts);
        h.Widget.SettingsFlyout.Hide();
        h.Quit();
    }
}
