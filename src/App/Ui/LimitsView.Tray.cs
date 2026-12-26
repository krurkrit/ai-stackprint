// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using Avalonia.Controls;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>Settings › Tray: the tray switches (<see cref="TraySettings.Tray"/>). Alerts have their own page (<see cref="AlertsSection"/>).</summary>
internal static partial class LimitsView
{
    public static Control TraySettingsPage(Ctx x) => Section("tray", T.Get("tray.title"), TraySettings.Tray(x.S.Settings, () => x.Host?.Apply()));
}
