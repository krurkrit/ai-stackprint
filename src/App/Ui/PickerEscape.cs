// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;

namespace AiStackprint.Ui;

/// <summary>
/// Esc in a color picker's pop-up cancels: the pop-up closes and the picker goes back to the color it opened with, so the pop-up's own
/// "save on close" finds nothing changed. Clicking outside still keeps what was picked.
/// </summary>
internal static class PickerEscape
{
    /// <summary>Call before the pop-up's own Closed handler is added: this one puts the color back first.</summary>
    public static void Add(Flyout flyout, ColorView view)
    {
        var start = view.Color;
        var cancelled = false;
        flyout.Opened += (_, _) =>
        {
            start = view.Color;
            cancelled = false;
        };
        ((Control)flyout.Content!).AddHandler(InputElement.KeyDownEvent, (_, e) =>
        {
            if (e.Key == Key.Escape)
            {
                cancelled = true;
                e.Handled = true;
                flyout.Hide();
            }
        }, RoutingStrategies.Tunnel);   // before a text box in it sees the key
        flyout.Closed += (_, _) =>
        {
            if (cancelled)
            {
                view.Color = start;
            }
        };
    }
}
