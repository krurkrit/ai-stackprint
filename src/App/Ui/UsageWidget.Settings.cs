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

        // over the widget, its top corner on the widget's on the side the widget is near (the card's shadow room taken off), growing inward
        var right = OnTheRight;
        SettingsFlyout = new Flyout();
        var flyout = SettingsFlyout;
        flyout.FlyoutPresenterClasses.Add(InfoFlyout.PresenterClass);   // no background, border or padding of its own: only the card shows
        flyout.Content = WidgetCard.Make(T.Get("widget.title"), flyout.Hide, TraySettings.Widget(_h.S, _h.Limits, _h.Apply, () => ActualThemeVariant == Avalonia.Styling.ThemeVariant.Dark));
        SettingsFlyout.Placement = PlacementMode.AnchorAndGravity;
        SettingsFlyout.PlacementAnchor = right ? Avalonia.Controls.Primitives.PopupPositioning.PopupAnchor.TopRight : Avalonia.Controls.Primitives.PopupPositioning.PopupAnchor.TopLeft;
        SettingsFlyout.PlacementGravity = right ? Avalonia.Controls.Primitives.PopupPositioning.PopupGravity.BottomLeft : Avalonia.Controls.Primitives.PopupPositioning.PopupGravity.BottomRight;
        SettingsFlyout.HorizontalOffset = right ? Sizes.ShadowRoom : -Sizes.ShadowRoom;
        SettingsFlyout.VerticalOffset = -Sizes.ShadowRoom;
        SettingsFlyout.ShowAt((Control)Content!);
    }
}
