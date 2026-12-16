// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

using Avalonia.Controls;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>
/// Settings › Benchmarks: the switch, the Artificial Analysis API key and Refresh now. The download is <see cref="BenchmarkUpdate"/> in Core; the Models page draws the chart.
/// The key is saved in state.json (machine only, never exported), shown nowhere after it is saved and never logged.
/// </summary>
internal static class BenchmarksSection
{
    private static bool _running;

    /// <summary>The switch is on and a key is saved: the benchmarks may be downloaded.</summary>
    public static bool Ready(Ctx x) => x.S.Settings.BenchmarksEnabled && !string.IsNullOrWhiteSpace(x.S.State.BenchmarkKey);

    /// <summary>Ready, and the last download is a day old or there is none.</summary>
    public static bool Due(Ctx x) => Ready(x) && !_running && BenchmarkUpdate.Due(x.S.State.BenchmarkCheckedUtc, DateTime.UtcNow);

    /// <summary>One download; remembers when and what it found. A failure keeps the copy in use.</summary>
    public static async Task<BenchmarkResult> Fetch(Ctx x)
    {
        _running = true;
        try
        {
            var r = await BenchmarkUpdate.RunAsync(x.S.State.BenchmarkKey ?? "");
            x.S.State.BenchmarkCheckedUtc = DateTime.UtcNow;
            x.S.State.BenchmarkResult = r.Message;
            StateStore.Save(x.S.State);
            return r;
        }
        finally { _running = false; }
    }

    public static void Open(Ctx x, string url) => Fire.Forget(OpenAsync(x, url));

    private static async Task OpenAsync(Ctx x, string url)
    {
        if (Uri.TryCreate(url, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps)
        {
            await x.Owner.Launcher.LaunchUriAsync(uri);
        }
    }

    public static Control Build(Ctx x)
    {
        var st = x.S.Settings;
        var on = new ToggleSwitch
        {
            IsChecked = st.BenchmarksEnabled,
            OnContent = "Download benchmark scores once a day",
            OffContent = "Download benchmark scores once a day"
        };
        on.IsCheckedChanged += (_, _) =>
        {
            st.BenchmarksEnabled = on.IsChecked == true;
            SettingsStore.Save(st);
        };
        var saved = !string.IsNullOrWhiteSpace(x.S.State.BenchmarkKey);
        var key = new TextBox
        {
            PasswordChar = '•',
            PlaceholderText = saved ? "A key is saved; paste a new one to replace it" : "Artificial Analysis API key",
            Width = Widths.DialogM
        };
        var result = new ContentControl();
        var save = Btn("Save key", () => SaveKey(x, key.Text), false, "save");
        var keyRow = saved ? Row(key, save, DangerBtn("Remove key", () => _ = RemoveKey(x), "delete")) : Row(key, save);

        var last = x.S.State.BenchmarkCheckedUtc is { } at ? $"Last download {at.ToLocalTime():yyyy-MM-dd HH:mm}: {x.S.State.BenchmarkResult}" : "Not downloaded yet.";
        return Section("trophy", "Benchmarks", new StackPanel
        {
            Spacing = Space.L,
            Children =
            {
                Txt($"Compares models on the Models page, using Artificial Analysis ({BenchmarkUpdate.Host}). Needs a free key. Off until you add one. " +
                "Downloads once a day at most and sends only the key, only to that host. The key stays on this computer and is never logged or exported; only its last 4 characters are shown.", TextSize.Small, false, Muted),
                Row(Btn("Artificial Analysis", () => Open(x, BenchmarkUpdate.Site + "/data-api"), false, "open"), Txt("Get a free key from your account there.", TextSize.Small, false, Muted)),
                on,
                keyRow,
                Txt(saved ? $"Key saved: {Masked(x.S.State.BenchmarkKey!)}" : "No key saved.", TextSize.Small, false, Muted),
                Row(Btn("Refresh now", async () =>
                {
                    if (!Ready(x))
                    {
                        result.Content = Txt("Turn the switch on and save a key first.", TextSize.Small, false, Muted);
                        return;
                    }

                    result.Content = Busy.Loading($"Asking {BenchmarkUpdate.Host}…");
                    var r = await Fetch(x);
                    result.Content = r.Ok
                        ? Txt(r.Message, TextSize.Small, false, Muted)
                        : Row(Icon("warning", IconSize.S).Themed(Avalonia.Controls.Documents.TextElement.ForegroundProperty, WarningMark), Txt(r.Message, TextSize.Small, false, Muted));
                }, false, "arrow_sync"), result),
                Txt(last, TextSize.Small, false, Muted)
            }
        });
    }

    /// <summary>
    /// A saved key as it may be shown: its last 4 characters after dots (••••3f9a), so two keys can be told apart; a key under 12 characters
    /// shows only dots, so no more than a third of it ever shows.
    /// </summary>
    internal static string Masked(string key)
    {
        const int Shown = 4, Shortest = 12;
        key = key.Trim();
        return key.Length < Shortest ? "••••" : "••••" + key[^Shown..];
    }

    private static void SaveKey(Ctx x, string? text)
    {
        if (!string.IsNullOrWhiteSpace(text))
        {
            x.S.State.BenchmarkKey = text.Trim();
            StateStore.Save(x.S.State);
            x.Refresh();
        }
    }

    /// <summary>Asks first (the key cannot be shown again to copy it back), then forgets it.</summary>
    private static async Task RemoveKey(Ctx x)
    {
        if (!await Dialogs.Confirm(x.Owner, "Remove key",
            "Remove the saved Artificial Analysis key? The Models page stops showing benchmark scores until you save a key again.", "Remove", danger: true))
        {
            return;
        }

        x.S.State.BenchmarkKey = null;
        StateStore.Save(x.S.State);
        x.Refresh();
    }
}
