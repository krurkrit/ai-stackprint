// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

using Avalonia.Controls;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

internal static partial class UpdateView
{
    /// <summary>A download is running (Update now, Update, or Update automatically): a second one is not started.</summary>
    private static bool _downloading;

    /// <summary>
    /// Update automatically, under the daily check and greyed out while it is off (it needs the check). A copy that cannot install itself
    /// (portable, AppImage, run from source) gets a line saying why instead of the switch.
    /// </summary>
    private static Control AutoSwitch(AiStackprint.Models.Settings st)
    {
        if (!SelfUpdate.CanInstall)
        {
            return Txt("Update automatically works only in a copy put in place by the installer (Setup.exe, .pkg). This copy is portable or run from source: use the release page.",
                TextSize.Description, false, Muted).With(t => t.TextWrapping = Avalonia.Media.TextWrapping.Wrap);
        }

        var c = TraySettings.Switch("Update automatically", st.AutoUpdate, on =>
        {
            st.AutoUpdate = on;
            SettingsStore.Save(st);
        }, "When the daily check finds a new version, it is downloaded in the background with its progress at the bottom right. It installs when you press Restart or quit the app.");
        TraySettings.Dim(c, st.CheckUpdates);
        return c;
    }

    /// <summary>
    /// Update (Settings), or a daily check with Update automatically on (<paramref name="auto"/>): the notice shows the download at once, then Restart.
    /// A version already downloaded in this run goes straight to Restart.
    /// </summary>
    private static void Update(Ctx x, UpdateCheck.Release r, bool auto)
    {
        if (_downloading)
        {
            Toast.Show($"Already downloading {r.Version}: see the card at the bottom right.", "arrow_sync", 4);
            return;
        }

        var body = Pin();
        if (SelfUpdate.Downloaded == r.Version)
        {
            ReadyCard(x, r, body);
            return;
        }

        Fire.Forget(InstallAsync(x, r, body, auto));
    }
}
