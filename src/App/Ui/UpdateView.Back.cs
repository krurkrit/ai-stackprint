// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

using Avalonia.Controls;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>Go back: install an earlier release that is still on GitHub (Settings › Updates, and the crash notice right after an update).</summary>
internal static partial class UpdateView
{
    /// <summary>The row on Settings › Updates; nothing for a copy that cannot install itself. The list of versions is read from github.com only when you ask for it.</summary>
    private static Control BackRow(Ctx x)
    {
        var host = new ContentControl();
        if (SelfUpdate.CanInstall)
        {
            host.Content = Row(Txt("Go back to an earlier version", TextSize.Body), Btn("Show earlier versions", () => Fire.Forget(LoadEarlierAsync(x, host)), false, "arrow_reset"));
        }

        return host;
    }

    private static async Task LoadEarlierAsync(Ctx x, ContentControl host)
    {
        host.Content = Busy.Loading("Reading the releases on GitHub…", 14);
        try
        {
            var list = await SelfUpdate.EarlierAsync();
            if (list.Count == 0)
            {
                host.Content = Txt("No earlier version is published on GitHub.", TextSize.Description, false, Muted);
                return;
            }

            var pick = new ComboBox { ItemsSource = list.Select(v => v.ToString()).ToList(), SelectedIndex = 0, MinWidth = Widths.FontSize };
            host.Content = Row(Txt("Go back to an earlier version", TextSize.Body), pick,
                Btn("Go back…", () => Fire.Forget(GoBackAsync(x, Version.Parse((string)pick.SelectedItem!))), false, "arrow_reset"));
        }
#pragma warning disable S2221 // Velopack reports a failed read as a plain System.Exception: the row shows it, the app must not close
        catch (Exception e)
#pragma warning restore S2221
        {
            host.Content = Row(Icon("warning", IconSize.S).Themed(Avalonia.Controls.Documents.TextElement.ForegroundProperty, WarningMark),
                Txt("Could not read the releases: " + e.Message, TextSize.Description, false, Muted), Btn("Retry", () => Fire.Forget(LoadEarlierAsync(x, host)), false, "arrow_sync"));
        }
    }

    /// <summary>Asks first (it names what happens), then downloads. Nothing is replaced before Restart or quitting.</summary>
    internal static async Task GoBackAsync(Ctx x, Version target)
    {
        var from = UpdateCheck.Label;
        if (_downloading || !await Dialogs.Confirm(x.Owner, $"Go back to AI Stackprint {target}?",
            $"• Downloads {target} from github.com (about 70 MB) and installs it when you press Restart or quit the app.\n" +
            "• A copy of your settings and saved state is made first: Settings › History puts it back.\n" +
            $"• {target} ignores settings that {from} added; they come back if you update again.\n" +
            $"• {from} is skipped: Update automatically will not install it again. Check now still offers it, and a newer version ends the skip.", $"Go back to {target}"))
        {
            return;
        }

        _downloading = true;
        try
        {
            await DownloadBackAsync(x, target, from);
        }
        finally
        {
            _downloading = false;
        }
    }

    private static async Task DownloadBackAsync(Ctx x, Version target, string from)
    {
        using var cts = new CancellationTokenSource();
        var percent = Txt("Downloading… 0%", TextSize.Description, false, Muted);
        var body = Pin();
        body.Content = Card(Head("arrow_reset", $"Going back to AI Stackprint {target}…", Accent), Row(Busy.Loading("", 14), percent), Row(Btn("Cancel", () =>
        {
            cts.Cancel();
            Toast.Unpin(_notice);
        })));
        try
        {
            if (await SelfUpdate.FindEarlierAsync(target) is not { } version)
            {
                BackFailed(body, $"AI Stackprint {target} is no longer published on GitHub.");
                return;
            }

            await SelfUpdate.DownloadAsync(version, p => Avalonia.Threading.Dispatcher.UIThread.Post(() => percent.Text = $"Downloading… {p}%"), cts.Token);
            VersionChange.Backup(from, target.ToString(), DateTime.Now);   // before anything is replaced; the package installs on Restart or quit
            x.S.State.SkippedVersion = from;
            x.S.State.WentBackFrom = from;
            StateStore.Save(x.S.State);
            body.Content = Card(Head("arrow_reset", "Ready, restart to go back", SuccessMark),
                Txt($"AI Stackprint {target} is downloaded. Restart now, or it installs when you quit the app. Your settings and data stay.", TextSize.Description, false, Muted)
                    .With(t => t.TextWrapping = Avalonia.Media.TextWrapping.Wrap),
                Row(Btn("Restart", () =>
                {
                    StateStore.Save(x.S.State);   // the app closes at once
                    SelfUpdate.Restart();
                }, true, "arrow_reset"), Btn("Later", () => Toast.Unpin(_notice))));
        }
        catch (OperationCanceledException) when (cts.IsCancellationRequested)
        {
            // Cancel: nothing to show
        }
#pragma warning disable S2221 // Velopack reports a missing or bad package, a failed download or a locked folder as a plain System.Exception: the card shows it, the app must not close
        catch (Exception e)
#pragma warning restore S2221
        {
            BackFailed(body, e.Message);
        }
    }

    private static void BackFailed(ContentControl body, string why) =>
        body.Content = Card(Head("warning", "Could not go back", WarningMark),
            Txt(why, TextSize.Description, false, Muted).With(t => t.TextWrapping = Avalonia.Media.TextWrapping.Wrap),
            Row(Btn("Close", () => Toast.Unpin(_notice))));

    /// <summary>The first start of the older version: it says so once, and offers the version that was left (which clears the skip).</summary>
    private static void WentBackCard(Ctx x, string current, string from)
    {
        var body = Pin();
        body.Content = Card(Head("arrow_reset", $"AI Stackprint went back to {current}", Accent),
            Txt($"{from} is skipped: it will not be installed on its own.", TextSize.Description, false, Muted),
            Row(Btn($"Update to {from}", () =>
            {
                x.S.State.SkippedVersion = null;
                StateStore.Save(x.S.State);
                Update(x, new UpdateCheck.Release(UpdateCheck.ParseTag(from) ?? UpdateCheck.Current, $"https://github.com/{UpdateCheck.Repo}/releases/tag/v{from}"), false);
            }, true, "arrow_sync"), Btn("Dismiss", () => Toast.Unpin(_notice))));
    }
}
