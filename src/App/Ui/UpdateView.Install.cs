// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

using Avalonia.Controls;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

internal static partial class UpdateView
{
    /// <summary>Update now: download with progress, then Restart (the second click is the confirm; nothing is replaced before it). Only for an installed copy (<see cref="SelfUpdate.CanInstall"/>).</summary>
    private static async Task InstallAsync(Ctx x, UpdateCheck.Release r, ContentControl status)
    {
        var bar = Txt("Downloading… 0%", TextSize.Small, false, Muted);
        status.Content = Row(Busy.Loading("", 14), bar);
        try
        {
            var info = await SelfUpdate.FindAsync();
            if (info == null)
            {
                status.Content = Txt("No update package was found for this copy. Use the release page.", TextSize.Small, false, Muted);
                return;
            }

            await SelfUpdate.DownloadAsync(info, p => Avalonia.Threading.Dispatcher.UIThread.Post(() => bar.Text = $"Downloading… {p}%"));
            status.Content = Row(Txt("Ready to install.", TextSize.Small), Btn("Restart", () => SelfUpdate.Restart(info), true, "arrow_sync"));
        }
        catch (Exception e) when (e is HttpRequestException or IOException or InvalidOperationException or OperationCanceledException)
        {
            status.Content = Row(Icon("warning", IconSize.S).Themed(Avalonia.Controls.Documents.TextElement.ForegroundProperty, WarningMark),
                Txt("Could not update: " + e.Message, TextSize.Small, false, Muted), Btn("Retry", () => Fire.Forget(InstallAsync(x, r, status)), false, "arrow_sync"));
        }
    }
}
