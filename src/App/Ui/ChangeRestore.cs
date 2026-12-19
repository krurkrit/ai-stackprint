// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Globalization;

using AiStackprint.Services;

namespace AiStackprint.Ui;

/// <summary>
/// Restore… on the History page and after an Agents sync replace: a confirm that lists what goes back, then <see cref="ChangeBackups.Restore"/> (what is there
/// now is backed up first, so it can be undone the same way), then a rescan, or a reload when the app's own data files went back (an import).
/// </summary>
internal static class ChangeRestore
{
    private const int Listed = 15;   // files named in the confirm; a dialog does not scroll

    /// <summary>Asks, then puts <paramref name="c"/> back; true when it was restored.</summary>
    public static async Task<bool> AskAsync(Ctx x, ChangeRecord c)
    {
        if (ChangeBackups.Why(c) is { } why)
        {
            await Dialogs.Message(x.Owner, "Not restored", why + ".");
            return false;
        }

        var lines = c.Entries.SelectMany(e => Lines(c, e)).ToList();
        var more = lines.Count > Listed ? $"\nand {lines.Count - Listed} more" : "";
        var usage = c.Kind == ChangeKind.Import && c.Item.Contains("usage", StringComparison.Ordinal) ? "\n\nThe usage days the import added stay." : "";
        var message = $"Puts back the copy from {c.When.ToString("d MMM HH:mm", CultureInfo.CurrentCulture)} ({c.What}). What is there now goes to the backups folder first, so this can be undone the same way."
            + $"{usage}\n\n{string.Join("\n", lines.Take(Listed))}{more}";
        if (!await Dialogs.Confirm(x.Owner, $"Restore {c.Item}{(c.Apps == "" ? "" : " in " + c.Apps)}?", message, "Restore"))
        {
            return false;
        }

        try
        {
            ChangeBackups.Restore(c, DataFolder.Backups);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            await Dialogs.Message(x.Owner, "Not restored", e.Message);
            return false;
        }

        if (c.Entries.Any(e => e.Path.StartsWith(DataFolder.Root, StringComparison.OrdinalIgnoreCase)))
        {
            x.Reload();   // the app's own settings, apps or projects went back: read them again before anything saves over them
        }
        else
        {
            x.Rescan();
        }

        return true;
    }

    private static IEnumerable<string> Lines(ChangeRecord c, ChangeEntry e)
    {
        if (e.Copy == null)
        {
            return [$"• {e.Path}  removed (kept in the new backup)"];
        }

        if (!e.IsFolder)
        {
            return [$"• {e.Path}  back to the old text"];
        }

        if (!Directory.Exists(e.Path))
        {
            return [$"• {e.Path}  back"];
        }

        return [e.Path, .. SetupFiles.Compare(e.Path, Path.Combine(c.Folder, e.Copy)).Where(f => f.State != SetupFileState.Same)
            .Select(f => $"• {f.Name}  {(f.State == SetupFileState.Changed ? "back to the old text" : f.State == SetupFileState.OnlyLeft ? "removed (kept in the new backup)" : "back")}")];
    }
}
