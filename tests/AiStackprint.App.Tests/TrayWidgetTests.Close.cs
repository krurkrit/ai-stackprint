// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

using Avalonia.Controls;
using Avalonia.Headless.XUnit;

using Xunit;

namespace AiStackprint.App.Tests;

/// <summary>Our own title bar's × with the tray on.</summary>
public sealed partial class TrayWidgetTests
{
    [AvaloniaFact]
    public void The_title_bar_close_button_hides_the_window_to_the_tray_and_the_app_keeps_running()
    {
        var h = Host(tray: true);
        h.Open(null);
        Dispatcher();
        var close = h.Main!.GetVisualDescendantsOf<Button>().First(b => ToolTip.GetTip(b) as string == "Close");
        Ui.Click(close);   // it called Close(), which counts as programmatic and quit the app
        Dispatcher();
        Assert.False(h.Quitting);
        Assert.True(h.Main!.InTray);
        Assert.NotNull(h.Tray);   // the tray icon stays until Quit in its menu
        Assert.Contains(_notes.Sent, a => a.Kind == AlertKind.InTray);
        Assert.Equal(0, _life.Shutdowns);
        h.Quit();
    }
}
