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
            PlaceholderText = saved ? T.Get("benchmarks.key.replace") : T.Get("benchmarks.key.hint"),
            Width = Widths.DialogM
        };
        var result = new ContentControl();
        var save = Btn(T.Get("benchmarks.saveKey"), () => SaveKey(x, key.Text), false, "save");
        var keyRow = saved ? Row(key, save, DangerBtn(T.Get("benchmarks.removeKey"), () => _ = RemoveKey(x), "delete")) : Row(key, save);

        var last = x.S.State.BenchmarkCheckedUtc is { } at ? T.Get("benchmarks.last", ("time", T.Date(at.ToLocalTime(), "date.sortable")), ("result", T.Said(x.S.State.BenchmarkResult))) : T.Get("benchmarks.notYet");
        return Section("trophy", T.Get("settings.page.benchmarks"), new StackPanel
        {
            Spacing = Space.L,
            Children =
            {
                Txt(T.Get("benchmarks.about", ("host", BenchmarkUpdate.Host)), TextSize.Description, false, Muted),
                Row(Btn("Artificial Analysis", () => Open(x, BenchmarkUpdate.Site + "/data-api"), false, "open"), Txt(T.Get("benchmarks.getKey"), TextSize.Description, false, Muted)),
                TraySettings.Labeled(on, T.Get("benchmarks.daily")),
                keyRow,
                Txt(saved ? T.Get("benchmarks.keySaved", ("key", Masked(x.S.State.BenchmarkKey!))) : T.Get("benchmarks.noKey"), TextSize.Description, false, Muted),
                Row(Btn(T.Get("benchmarks.refresh"), async () =>
                {
                    if (!Ready(x))
                    {
                        result.Content = Txt(T.Get("benchmarks.first"), TextSize.Description, false, Muted);
                        return;
                    }

                    result.Content = Busy.Loading(T.Get("limits.asking", ("host", BenchmarkUpdate.Host)));
                    var r = await Fetch(x);
                    result.Content = r.Ok
                        ? Txt(T.Get(r.Message), TextSize.Description, false, Muted)
                        : Row(Icon("warning", IconSize.S).Themed(Avalonia.Controls.Documents.TextElement.ForegroundProperty, WarningMark), Txt(T.Get(r.Message), TextSize.Description, false, Muted));
                }, false, "arrow_sync"), result),
                Txt(last, TextSize.Description, false, Muted)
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
        if (!await Dialogs.Confirm(x.Owner, T.Get("benchmarks.remove.title"),
            T.Get("benchmarks.remove.text"), T.Get("benchmarks.remove"), danger: true))
        {
            return;
        }

        x.S.State.BenchmarkKey = null;
        StateStore.Save(x.S.State);
        x.Refresh();
    }
}
