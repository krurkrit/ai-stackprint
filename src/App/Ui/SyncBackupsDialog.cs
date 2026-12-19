// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Globalization;

using AiStackprint.Services;

using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>
/// "Backups" on the Agents sync page: what Agents sync replaced (its own <c>backups/sync-…</c> folders), newest first, and Restore for each
/// (<see cref="ChangeBackups.Restore"/>, after a confirm that lists what goes back). A copy that changed since, or one already restored, says why it cannot.
/// </summary>
internal static class SyncBackupsDialog
{
    private const int Listed = 15;   // files named in the confirm; a dialog does not scroll

    public static Task Show(Ctx x) => Build(x).ShowDialog(x.Owner);

    internal static Window Build(Ctx x)
    {
        var body = new ContentControl();
        void Fill() => Busy.Into(body, "Reading the backups…", _ => ChangeBackups.List(DataFolder.Backups).Where(b => b.Kind == ChangeKind.Sync).Select(b => (b, ChangeBackups.Why(b))).ToList(),
            list => Table(list, b => Fire.Forget(RestoreThen(b))));
        async Task RestoreThen(ChangeRecord b)
        {
            if (await RestoreAsync(x, b))
            {
                Fill();
            }
        }

        Fill();
        var w = new Window();
        Dialogs.Chrome(w, "Agents sync backups", body, Widths.DialogXL,
            Btn("Open the backups folder", () => PathUtil.OpenFolder(DataFolder.Backups)), Btn("Close", w.Close, true).With(b => b.IsCancel = true));
        return w;
    }

    private static Control Table(IReadOnlyList<(ChangeRecord Backup, string? Why)> backups, Action<ChangeRecord> restore)
    {
        var note = Txt($"Backups stay in {DataFolder.Backups} until you delete them there. Copies made by \"Copy to\" have none: remove them on the Skills page.", TextSize.Small, false, Muted)
            .With(t => t.TextWrapping = TextWrapping.Wrap);
        if (backups.Count == 0)
        {
            return new StackPanel { Spacing = Space.L, Children = { Txt("Nothing here yet: Agents sync makes a backup each time it replaces a skill or saves a change.", TextSize.Body).With(t => t.TextWrapping = TextWrapping.Wrap), note } };
        }

        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,Auto,*,*,Auto"), ColumnSpacing = Space.L, RowSpacing = Space.M };
        grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
        string[] heads = ["When", "App", "Item", "Now", ""];
        for (var c = 0; c < heads.Length; c++)
        {
            Put(grid, 0, c, Txt(heads[c], TextSize.Small, false, Muted));
        }

        var row = 1;
        foreach (var (b, why) in backups)
        {
            grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            Put(grid, row, 0, Txt(b.When.ToString("d MMM HH:mm", CultureInfo.CurrentCulture), TextSize.Body));
            Put(grid, row, 1, Txt(b.Apps, TextSize.Body));
            Put(grid, row, 2, new StackPanel { Children = { Txt(b.Item, TextSize.Body, true), Txt(b.What, TextSize.Small, false, Muted).With(t => t.TextWrapping = TextWrapping.Wrap) } });
            Put(grid, row, 3, Txt(why ?? "Unchanged since", TextSize.Small, false, why == null || b.Restored != null ? Muted : WarningKey).With(t => t.TextWrapping = TextWrapping.Wrap));
            var button = Btn("Restore…", () => restore(b), false, "arrow_reset").With(o => o.IsEnabled = why == null);
            button.VerticalAlignment = VerticalAlignment.Top;
            Put(grid, row++, 4, button);
        }

        return new StackPanel { Spacing = Space.L, Children = { new ScrollViewer { MaxHeight = Heights.Viewer, Content = grid }, note } };
    }

    private static void Put(Grid grid, int row, int col, Control c)
    {
        Grid.SetRow(c, row);
        Grid.SetColumn(c, col);
        grid.Children.Add(c);
    }

    /// <summary>Asks, then puts <paramref name="b"/> back; true when it was restored (the app has rescanned).</summary>
    public static async Task<bool> RestoreAsync(Ctx x, ChangeRecord b)
    {
        if (ChangeBackups.Why(b) is { } why)
        {
            await Dialogs.Message(x.Owner, "Not restored", why + ".");
            return false;
        }

        var lines = b.Entries.SelectMany(Lines).ToList();
        var more = lines.Count > Listed ? $"\nand {lines.Count - Listed} more" : "";
        var message = $"Puts back {b.Apps}'s copy from {b.When.ToString("d MMM HH:mm", CultureInfo.CurrentCulture)}. What is there now goes to the backups folder first, so this can be undone the same way."
            + $"\n\n{string.Join("\n", lines.Take(Listed))}{more}";
        if (!await Dialogs.Confirm(x.Owner, $"Restore {b.Item} in {b.Apps}?", message, "Restore"))
        {
            return false;
        }

        try
        {
            ChangeBackups.Restore(b, DataFolder.Backups);
            x.Rescan();
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            await Dialogs.Message(x.Owner, "Not restored", e.Message);
            return false;
        }

        IEnumerable<string> Lines(ChangeEntry e)
        {
            if (e.Copy == null)
            {
                return [$"• {e.Path}  removed (kept in the new backup)"];
            }

            if (!e.IsFolder)
            {
                return [$"• {e.Path}  back to the old text"];
            }

            return [e.Path, .. SetupFiles.Compare(e.Path, Path.Combine(b.Folder, e.Copy)).Where(f => f.State != SetupFileState.Same)
                .Select(f => $"• {f.Name}  {(f.State == SetupFileState.Changed ? "back to the old text" : f.State == SetupFileState.OnlyLeft ? "removed (kept in the new backup)" : "back")}")];
        }
    }
}
