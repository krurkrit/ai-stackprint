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
            if (SelfUpdate.CanInstall && await SelfUpdate.FindAsync() is { } v)
            {
                var r = new UpdateCheck.Release(v, $"https://github.com/{UpdateCheck.Repo}/releases");
                if (x.S.Settings.AutoUpdate)
                {
                    Update(x, r, true);
                }
                else
                {
                    Notice(x, r);
                }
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
        Row(Icon(icon, IconSize.S).Themed(Avalonia.Controls.Documents.TextElement.ForegroundProperty, key), Txt(text, TextSize.Badge, true));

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
            canInstall ? Row(Btn("Update now", () => Fire.Forget(InstallAsync(x, r, body, false)), true, "arrow_sync"), release, later) : Row(release, later));
    }

    /// <summary>
    /// Update now, Update, or Update automatically (<paramref name="auto"/>: "Updating AI Stackprint to …"): download with progress, then the Ready card.
    /// Nothing is replaced before Restart or quitting. Later while downloading stops the download; the next check offers it again.
    /// </summary>
    private static async Task InstallAsync(Ctx x, UpdateCheck.Release r, ContentControl body, bool auto)
    {
        if (_downloading)
        {
            return;
        }

        _downloading = true;
        try
        {
            await DownloadAsync(x, r, body, auto);
        }
        finally
        {
            _downloading = false;
        }
    }

    private static async Task DownloadAsync(Ctx x, UpdateCheck.Release r, ContentControl body, bool auto)
    {
        using var cts = new CancellationTokenSource();
        var percent = Txt("Downloading… 0%", TextSize.Description, false, Muted);
        body.Content = Card(Head("arrow_sync", auto ? $"Updating AI Stackprint to {r.Version}…" : $"AI Stackprint {r.Version} is available", Accent),
            Row(Busy.Loading("", 14), percent),
            Row(Btn("Release page", () => Open(x, r), false, "open"), Btn("Later", () =>
            {
                cts.Cancel();
                Toast.Unpin(_notice);
            })));
        try
        {
            if (await SelfUpdate.FindAsync() is not { } version)
            {
                Failed(x, r, body, "No update package was found for this copy.", auto);
                return;
            }

            await SelfUpdate.DownloadAsync(version, p => Avalonia.Threading.Dispatcher.UIThread.Post(() => percent.Text = $"Downloading… {p}%"), cts.Token);
            ReadyCard(x, r with { Version = version }, body);
        }
        catch (OperationCanceledException) when (cts.IsCancellationRequested)
        {
            // Later: nothing to show
        }
#pragma warning disable S2221 // Velopack reports a missing or bad package, a failed download or a locked folder as a plain System.Exception: the card shows it, the app must not close
        catch (Exception e)
#pragma warning restore S2221
        {
            Failed(x, r, body, e.Message, auto);
        }
    }

    /// <summary>Downloaded. Restart closes the app, applies it and opens the new version. Later closes the card: it installs when the app quits (or at the next start if the app could not finish).</summary>
    private static void ReadyCard(Ctx x, UpdateCheck.Release r, ContentControl body) =>
        body.Content = Card(Head("arrow_sync", "Ready, restart to finish", SuccessMark),
            Txt($"AI Stackprint {r.Version} is downloaded. Restart now, or it installs when you quit the app. Your settings and data stay.", TextSize.Description, false, Muted)
                .With(t => t.TextWrapping = Avalonia.Media.TextWrapping.Wrap),
            Row(Btn("Restart", () =>
            {
                StateStore.Save(x.S.State);   // the app closes at once
                SelfUpdate.Restart();
            }, true, "arrow_sync"), Btn("Later", () => Toast.Unpin(_notice))));

    private static void Failed(Ctx x, UpdateCheck.Release r, ContentControl body, string why, bool auto) =>
        body.Content = Card(Head("warning", "Could not update", WarningMark),
            Txt("The update could not be downloaded or read. Try again, or use the release page.", TextSize.Description, false, Muted).With(t => ToolTip.SetTip(t, why)),
            Row(Btn("Retry", () => Fire.Forget(InstallAsync(x, r, body, auto)), true, "arrow_sync"), Btn("Release page", () => Open(x, r), false, "open"), Btn("Later", () => Toast.Unpin(_notice))));
}
