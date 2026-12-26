// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

using Avalonia.Controls;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>Settings › Usage archive (<see cref="UsageArchive"/>): the switch, how many days are kept, what is saved, and clearing it.</summary>
internal static class UsageArchiveSection
{
    /// <summary>The days offered; a value set in settings.json that is none of these is shown too.</summary>
    private static readonly int[] _options = [30, 60, 90];

    public static Control Build(Ctx x)
    {
        var st = x.S.Settings;
        var archive = x.Archive;
        var on = new ToggleSwitch
        {
            IsChecked = st.UsageArchiveEnabled,
        };
        on.IsCheckedChanged += (_, _) =>
        {
            st.UsageArchiveEnabled = on.IsChecked == true;
            SettingsStore.Save(st);
        };
        var saved = new ContentControl();
        var keep = new ContentControl();
        void Saved() => saved.Content = Info(x);
        void Keep()
        {
            var days = UsageArchive.Days(st.UsageArchiveDays);
            keep.Content = Segmented([.. _options.Concat(_options.Contains(days) ? [] : [days]).Order().Select(d => (T.Get("common.days", ("count", d)), d.ToString()))], days.ToString(), v =>
            {
                st.UsageArchiveDays = int.Parse(v);
                SettingsStore.Save(st);
                archive?.Trim();   // older days go now
                Keep();
                Saved();
            });
        }

        Keep();
        Saved();
        return Section("archive", T.Get("settings.page.archive"), new StackPanel
        {
            Spacing = Space.L,
            Children =
            {
                Txt(T.Get("archive.about"), TextSize.Description, false, Muted),
                TraySettings.Labeled(on, T.Get("archive.keep")),
                Row(Txt(T.Get("archive.keepFor"), TextSize.Badge, true), keep, Txt(T.Get("archive.keepFor.note"), TextSize.Description, false, Muted)),
                saved,
                archive == null ? new Panel() : Row(Btn(T.Get("common.openFolder"), () => OpenFolder(archive), false, "folder_open"), DangerBtn(T.Get("archive.clear"), () => Clear(x, Saved), "delete")),
                Txt(T.Get("archive.included"), TextSize.Description, false, Muted)
            }
        });
    }

    private static Control Info(Ctx x)
    {
        if (x.Archive is not { } a)
        {
            return Txt(T.Get("archive.notHere"), TextSize.Description, false, Muted);
        }

        var ids = a.AppIds();
        string kept;
        if (ids.Count == 0)
        {
            kept = T.Get("archive.nothing");
        }
        else
        {
            var spans = ids.Select(a.Span).OfType<(DateOnly First, DateOnly Last)>().ToList();
            kept = T.Get("archive.saved", ("size", LogViewer.Size(a.Bytes())), ("from", T.Date(spans.Min(s => s.First).ToDateTime(TimeOnly.MinValue), "date.dayMonthYear")), ("to", T.Date(spans.Max(s => s.Last).ToDateTime(TimeOnly.MinValue), "date.dayMonthYear")),
                ("apps", string.Join(", ", ids.Select(i => x.S.Defs.FirstOrDefault(d => d.Id == i)?.Name ?? i))));
        }

        return new StackPanel
        {
            Spacing = Space.S,
            Children =
            {
                Txt(kept, TextSize.Description),
                Txt(T.Get("archive.readings", ("size", LogViewer.Size(x.Limits.History.Bytes())), ("folder", Path.Combine("cache", "limits"))), TextSize.Description, false, Muted),
                Txt(T.Get("archive.folder", ("path", a.Folder)), TextSize.Description, false, Muted)
            }
        };
    }

    private static void OpenFolder(UsageArchive archive)
    {
        Directory.CreateDirectory(archive.Folder);
        PathUtil.OpenFolder(archive.Folder);
    }

    private static void Clear(Ctx x, Action saved) => Fire.Forget(ClearAsync(x, saved));

    private static async Task ClearAsync(Ctx x, Action saved)
    {
        if (x.Archive is not { } a || a.Files().Count == 0)
        {
            Toast.Show(T.Get("archive.nothingYet"), "info");
            return;
        }

        var ok = await Dialogs.Confirm(x.Owner, T.Get("archive.clear.title"),
            T.Get("archive.clear.text", ("count", a.Files().Count), ("size", LogViewer.Size(a.Bytes())), ("folder", a.Folder)), T.Get("archive.clear.button"), true);
        if (!ok)
        {
            return;
        }

        var failed = a.Clear();
        Toast.Show(failed.Count == 0 ? T.Get("archive.cleared") : T.Get("archive.notMoved", ("count", failed.Count)), failed.Count == 0 ? "delete" : "warning", 4);
        saved();
    }
}
