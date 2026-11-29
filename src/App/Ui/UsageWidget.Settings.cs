// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using Avalonia.Controls;

namespace AiStackprint.Ui;

/// <summary>The gear's pop-up: the widget's own settings (<see cref="TraySettings.Widget"/>); the tray's are in the tray menu's Settings.</summary>
internal sealed partial class UsageWidget
{
    /// <summary>The gear pop-up last opened (tests read it).</summary>
    internal Flyout? SettingsFlyout { get; private set; }

    public void OpenSettings()
    {
        if (_gear == null)
        {
            return;
        }

        var body = TraySettings.Widget(_h.S, _h.Limits, _h.Apply);
        body.Width = Widths.Widget - 2 * Space.XXL;
        var panel = new InfoPanel("Widget") { Children = { body } };
        SettingsFlyout = InfoFlyout.Make(panel, PlacementMode.BottomEdgeAlignedRight);
        SettingsFlyout.ShowAt(_gear);
    }
}
