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
            OnContent = "Keep usage counts",
            OffContent = "Keep usage counts"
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
            keep.Content = Segmented([.. _options.Concat(_options.Contains(days) ? [] : [days]).Order().Select(d => ($"{d} days", d.ToString()))], days.ToString(), v =>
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
        return Section("archive", "Usage archive", new StackPanel
        {
            Spacing = Space.L,
            Children =
            {
                Txt("Keeps the counts of each day (tokens, replies, cost inputs, project names, hours, sessions) so the Usage page still has them after a tool deletes its logs: " +
                    "Claude Code removes transcripts older than 30 days. No prompts, replies, file names or paths are kept, and nothing leaves this computer.", TextSize.Small, false, Muted),
                on,
                Row(Txt("Keep for", TextSize.Small, true), keep, Txt("Older days are deleted. The limit readings follow it at the next start.", TextSize.Small, false, Muted)),
                saved,
                archive == null ? new Panel() : Row(Btn("Open folder", () => OpenFolder(archive), false, "folder_open"), Btn("Clear the archive…", () => Clear(x, Saved), false, "delete")),
                Txt("Included in Settings › Export and import (tick “Usage archive”); an import never replaces a day you have more of.", TextSize.Caption, false, Muted)
            }
        });
    }

    private static Control Info(Ctx x)
    {
        if (x.Archive is not { } a)
        {
            return Txt("The archive is not available here.", TextSize.Small, false, Muted);
        }

        var ids = a.AppIds();
        string kept;
        if (ids.Count == 0)
        {
            kept = "Nothing is saved yet.";
        }
        else
        {
            var spans = ids.Select(a.Span).OfType<(DateOnly First, DateOnly Last)>().ToList();
            kept = $"Saved: {LogViewer.Size(a.Bytes())} · {spans.Min(s => s.First):d MMM yyyy} to {spans.Max(s => s.Last):d MMM yyyy} · {string.Join(", ", ids.Select(i => x.S.Defs.FirstOrDefault(d => d.Id == i)?.Name ?? i))}";
        }

        return new StackPanel
        {
            Spacing = Space.S,
            Children =
            {
                Txt(kept, TextSize.Small),
                Txt($"Limit readings (Plan & limits): {LogViewer.Size(x.Limits.History.Bytes())} in {Path.Combine("cache", "limits")}", TextSize.Small, false, Muted),
                Txt("Folder: " + a.Folder, TextSize.Caption, false, Muted)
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
            Toast.Show("Nothing is saved yet", "info");
            return;
        }

        var ok = await Dialogs.Confirm(x.Owner, "Clear the usage archive?",
            $"Moves the {a.Files().Count} file(s) ({LogViewer.Size(a.Bytes())}) in {a.Folder} to the Recycle Bin or Trash. The Usage page then shows only what the tools' own logs still hold, " +
            "and the days they deleted are gone from it. The limit readings are not touched.", "Clear", true);
        if (!ok)
        {
            return;
        }

        var failed = a.Clear();
        Toast.Show(failed.Count == 0 ? "Usage archive cleared" : $"{failed.Count} file(s) could not be moved", failed.Count == 0 ? "delete" : "warning", 4);
        saved();
    }
}
