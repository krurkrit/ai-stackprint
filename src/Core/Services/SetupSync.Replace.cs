// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>Replacing a whole skill folder with another app's copy, after the folder is copied to <c>backups/sync-…</c> (<see cref="SyncBackups"/>).</summary>
public static partial class SetupSync
{
    /// <summary>Why the skill folder <paramref name="target"/> cannot be replaced, or null when it can.</summary>
    public static string? CannotReplace(string target) =>
        !Directory.Exists(target) ? "Its folder is not there any more." :
        new DirectoryInfo(target).LinkTarget is { } link ? $"Its folder is a link to {link}, so it is left alone." : null;

    /// <summary>What replacing <paramref name="target"/> with <paramref name="source"/> does to each file: changed (replaced), only in the target (removed), only in the source (added).</summary>
    public static IReadOnlyList<SetupFile> ReplaceFiles(string target, string source) => [.. SetupFiles.Compare(target, source).Where(f => f.State != SetupFileState.Same)];

    /// <summary>"2 changed, 1 added, 1 removed" for <see cref="ReplaceFiles"/>.</summary>
    public static string Summary(IReadOnlyList<SetupFile> files)
    {
        var parts = new List<string>();
        void Add(SetupFileState s, string word)
        {
            var n = files.Count(f => f.State == s);
            if (n > 0)
            {
                parts.Add($"{n} {word}");
            }
        }

        Add(SetupFileState.Changed, "changed");
        Add(SetupFileState.OnlyRight, "added");
        Add(SetupFileState.OnlyLeft, "removed");
        return parts.Count == 0 ? "no file differs" : string.Join(", ", parts);
    }

    /// <summary>
    /// Makes the skill folder <paramref name="target"/> a copy of <paramref name="source"/>: the old folder (hidden files too) is copied to a new backup first, and
    /// files only in the old one are removed. Refused when <paramref name="target"/> is a link, or no longer matches <paramref name="seen"/> (its
    /// <see cref="SyncBackups.Stamp"/> when the page showed it; null: not checked). Returns the backup folder.
    /// </summary>
    public static string Replace(string source, string target, string? seen, string backups, string apps, string item, Func<DateTime>? now = null)
    {
        if (!File.Exists(Path.Combine(source, "SKILL.md")))
        {
            throw new InvalidOperationException("The copy to replace it with has no SKILL.md.");
        }

        if (CannotReplace(target) is { } why)
        {
            throw new InvalidOperationException(why);
        }

        if (seen != null && SyncBackups.Stamp(target) != seen)
        {
            throw new IOException($"{target} changed on disk after this page opened. Nothing was replaced.");
        }

        var when = now?.Invoke() ?? DateTime.Now;
        var what = "Skill · " + Summary(ReplaceFiles(target, source));
        var folder = SyncBackups.NewFolder(backups, when);
        var copy = SyncBackups.Keep(target, folder, 1);
        try
        {
            SyncBackups.PutFolder(source, target);
        }
        finally
        {
            // saved even when the swap failed half way, so Restore can put the old folder back
            SyncBackups.Save(new SyncBackup(when, apps, item, what, [new SyncBackupEntry(target, copy, SyncBackups.Stamp(target), true)]) { Folder = folder });
        }

        return folder;
    }
}
