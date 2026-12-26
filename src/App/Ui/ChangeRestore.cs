// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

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
            await Dialogs.Message(x.Owner, T.Get("history.restore.failed"), T.Get(why) + ".");
            return false;
        }

        var lines = c.Entries.SelectMany(e => Lines(c, e)).ToList();
        var more = lines.Count > Listed ? "\n" + T.Get("history.more", ("count", lines.Count - Listed)) : "";
        var usage = c.Kind == ChangeKind.Import && c.Item.Contains("usage", StringComparison.Ordinal) ? "\n\n" + T.Get("history.restore.usage") : "";
        var message = T.Get("history.restore.confirm", ("time", T.Date(c.When, "date.dayMonthTime")), ("what", c.What))
            + $"{usage}\n\n{string.Join("\n", lines.Take(Listed))}{more}";
        var title = c.Apps == "" ? T.Get("history.restore.title", ("item", c.Item)) : T.Get("history.restore.titleApps", ("item", c.Item), ("apps", c.Apps));
        if (!await Dialogs.Confirm(x.Owner, title, message, T.Get("history.about.restore")))
        {
            return false;
        }

        try
        {
            ChangeBackups.Restore(c, DataFolder.Backups);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            await Dialogs.Message(x.Owner, T.Get("history.restore.failed"), T.Error(e));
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
            return ["• " + T.Get("history.restore.removed", ("path", e.Path))];
        }

        if (!e.IsFolder)
        {
            return ["• " + T.Get("history.restore.oldText", ("path", e.Path))];
        }

        if (!Directory.Exists(e.Path))
        {
            return ["• " + T.Get("history.restore.back", ("path", e.Path))];
        }

        return [e.Path, .. SetupFiles.Compare(e.Path, Path.Combine(c.Folder, e.Copy)).Where(f => f.State != SetupFileState.Same)
            .Select(f => "• " + (f.State == SetupFileState.Changed ? T.Get("history.restore.oldText", ("path", f.Name)) : f.State == SetupFileState.OnlyLeft ? T.Get("history.restore.removed", ("path", f.Name)) : T.Get("history.restore.back", ("path", f.Name))))];
    }
}
