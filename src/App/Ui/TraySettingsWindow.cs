// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;

namespace AiStackprint.Ui;

/// <summary>
/// The tray menu's Settings: the tray switches (<see cref="TraySettings.Tray"/>) in a small window at the bottom right, drawn like the widget's
/// gear pop-up, so the main window is not loaded. It closes on ×, Esc, or when another window is chosen.
/// </summary>
internal sealed class TraySettingsWindow : Window
{
    public TraySettingsWindow(AppHost h)
    {
        Title = T.Get("tray.settingsTitle");
        WindowDecorations = WindowDecorations.None;
        Background = Brushes.Transparent;
        TransparencyLevelHint = [WindowTransparencyLevel.Transparent];
        SizeToContent = SizeToContent.WidthAndHeight;   // the card wraps the body, as in the widget's gear pop-up
        CanResize = false;
        ShowInTaskbar = false;
        Topmost = true;
        Content = WidgetCard.Make(T.Get("tray.title"), Close, TraySettings.Tray(h.S.Settings, h.Apply));   // drawn like the widget
        // its card's bottom and right borders at the bottom right of the work area, as the alerts; placed again once its size is known
        Opened += (_, _) => TrayNotice.Place(this, Sizes.ScreenEdge - Sizes.ShadowRoom);
        SizeChanged += (_, _) => TrayNotice.Place(this, Sizes.ScreenEdge - Sizes.ShadowRoom);
        KeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape)
            {
                Close();
            }
        };
        Deactivated += (_, _) => Close();
    }
}
