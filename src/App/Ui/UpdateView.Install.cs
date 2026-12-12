// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

using Avalonia.Controls;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

internal static partial class UpdateView
{
    /// <summary>Test seam (<see cref="SelfUpdate.LocalSource"/>): shows the notice for a package found in the local folder.</summary>
    private static async Task LocalNoticeAsync(Ctx x)
    {
        try
        {
            if (SelfUpdate.CanInstall && await SelfUpdate.FindAsync() is { } info)
            {
                Notice(x, new UpdateCheck.Release(new Version(info.TargetFullRelease.Version.Major, info.TargetFullRelease.Version.Minor, info.TargetFullRelease.Version.Patch), $"https://github.com/{UpdateCheck.Repo}/releases"));
            }
        }
        catch (Exception e) when (e is IOException or InvalidOperationException)
        {
            Toast.Show("Local update source: " + e.Message, "warning", 8);
        }
    }

    private static StackPanel Card(Control title, params Control[] rest)
    {
        var c = new StackPanel { Spacing = Space.M };
        c.Children.Add(title);
        c.Children.AddRange(rest);
        return c;
    }

    private static Control Head(string icon, string text, string key) =>
        Row(Icon(icon, IconSize.S).Themed(Avalonia.Controls.Documents.TextElement.ForegroundProperty, key), Txt(text, TextSize.Small, true));

    private static void Dismiss(Ctx x, UpdateCheck.Release r)
    {
        x.S.State.UpdateDismissed = r.Version.ToString();
        StateStore.Save(x.S.State);
        Toast.Unpin(_notice);
    }

    /// <summary>A new version is out. Later puts this version off until a newer one comes out.</summary>
    private static void Available(Ctx x, UpdateCheck.Release r, ContentControl body)
    {
        var canInstall = SelfUpdate.CanInstall;
        var release = Btn("Release page", () =>
        {
            Open(x, r);
            Toast.Unpin(_notice);
        }, !canInstall, "open");
        var later = Btn("Later", () => Dismiss(x, r));
        body.Content = Card(Head("arrow_sync", $"AI Stackprint {r.Version} is available", Accent),
            canInstall ? Row(Btn("Update now", () => Fire.Forget(InstallAsync(x, r, body)), true, "arrow_sync"), release, later) : Row(release, later));
    }

    /// <summary>Update now: download with progress, then the Ready card. Nothing is replaced before Restart. Later while downloading stops the download and shows this notice again at the next start.</summary>
    private static async Task InstallAsync(Ctx x, UpdateCheck.Release r, ContentControl body)
    {
        using var cts = new CancellationTokenSource();
        var percent = Txt("Downloading… 0%", TextSize.Small, false, Muted);
        body.Content = Card(Head("arrow_sync", $"AI Stackprint {r.Version} is available", Accent),
            Row(Busy.Loading("", 14), percent),
            Row(Btn("Release page", () => Open(x, r), false, "open"), Btn("Later", () =>
            {
                cts.Cancel();
                Toast.Unpin(_notice);
            })));
        try
        {
            var info = await SelfUpdate.FindAsync();
            if (info == null)
            {
                Failed(x, r, body, "No update package was found for this copy.");
                return;
            }

            await SelfUpdate.DownloadAsync(info, p => Avalonia.Threading.Dispatcher.UIThread.Post(() => percent.Text = $"Downloading… {p}%"), cts.Token);
            ReadyCard(r, body, info);
        }
        catch (OperationCanceledException) when (cts.IsCancellationRequested)
        {
            // Later: nothing to show
        }
#pragma warning disable S2221 // Velopack reports a missing or bad package, a failed download or a locked folder as a plain System.Exception: the card shows it, the app must not close
        catch (Exception e)
#pragma warning restore S2221
        {
            Failed(x, r, body, e.Message);
        }
    }

    /// <summary>Downloaded. Restart closes the app, applies it and opens the new version. Later keeps the download and shows this notice again at the next start.</summary>
    private static void ReadyCard(UpdateCheck.Release r, ContentControl body, Velopack.UpdateInfo info) =>
        body.Content = Card(Head("arrow_sync", $"Ready to install {r.Version}", SuccessMark),
            Txt("The app closes and opens again. Your settings and data stay.", TextSize.Small, false, Muted),
            Row(Btn("Restart", () => SelfUpdate.Restart(info), true, "arrow_sync"), Btn("Later", () => Toast.Unpin(_notice))));

    private static void Failed(Ctx x, UpdateCheck.Release r, ContentControl body, string why) =>
        body.Content = Card(Head("warning", "Could not update", WarningMark),
            Txt("The update could not be downloaded or read. Try again, or use the release page.", TextSize.Small, false, Muted).With(t => ToolTip.SetTip(t, why)),
            Row(Btn("Retry", () => Fire.Forget(InstallAsync(x, r, body)), true, "arrow_sync"), Btn("Release page", () => Open(x, r), false, "open"), Btn("Later", () => Toast.Unpin(_notice))));
}
