// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;

namespace AiStackprint.Services;

/// <summary>Replacing a whole skill folder with another app's copy, after the folder is copied to <c>backups/sync-…</c> (<see cref="ChangeBackups"/>).</summary>
public static partial class SetupSync
{
    /// <summary>
    /// Why the skill folder <paramref name="target"/> of <paramref name="app"/> cannot be replaced, or null when it can: it must hold a SKILL.md, sit directly in
    /// one of the app's User skill folders (or its shared agents folder), and be neither a link nor hold one (a backup cannot keep a link).
    /// </summary>
    public static string? CannotReplace(string target, AppDefinition app)
    {
        if (!Directory.Exists(target))
        {
            return "Its folder is not there any more.";
        }

        if (new DirectoryInfo(target).LinkTarget is { } link)
        {
            return $"Its folder is a link to {link}, so it is left alone.";
        }

        if (!File.Exists(Path.Combine(target, "SKILL.md")))
        {
            return "Its folder has no SKILL.md, so it is left alone.";
        }

        var roots = app.Skills.Where(r => r.Level == "User" && r.Layout == "skill-folders" && !r.Bundled && PathUtil.OsMatches(r.Os)).Select(r => PathUtil.Expand(r.Path))
            .Concat(app.SharedSkills is { } shared ? [PathUtil.Expand(shared)] : []);
        var parent = Path.GetFullPath(Path.GetDirectoryName(Path.GetFullPath(target))!).TrimEnd('/', '\\');
        if (!roots.Any(r => string.Equals(Path.GetFullPath(r).TrimEnd('/', '\\'), parent, StringComparison.OrdinalIgnoreCase)))
        {
            return $"It is not in one of {app.Name}'s skills folders, so it is left alone.";
        }

        return Directory.EnumerateDirectories(target, "*", new EnumerationOptions { RecurseSubdirectories = true, AttributesToSkip = 0, IgnoreInaccessible = true })
            .FirstOrDefault(d => new DirectoryInfo(d).LinkTarget != null) is { } inner
            ? $"It holds a link ({Path.GetRelativePath(target, inner)}), which a backup cannot keep, so it is left alone." : null;
    }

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
    /// Makes <paramref name="app"/>'s skill folder <paramref name="target"/> a copy of <paramref name="source"/>: the old folder (hidden files too) is copied to a new
    /// backup first, and files only in the old one are removed. Refused when <see cref="CannotReplace"/> gives a reason, or (a <see cref="SyncConflictException"/>)
    /// when it no longer matches <paramref name="seen"/>, its <see cref="ChangeBackups.Stamp"/> when the page showed it (null: not checked). Returns the backup folder.
    /// </summary>
    public static string Replace(string source, string target, AppDefinition app, string? seen, string backups, string item, Func<DateTime>? now = null)
    {
        if (!File.Exists(Path.Combine(source, "SKILL.md")))
        {
            throw new InvalidOperationException("The copy to replace it with has no SKILL.md.");
        }

        if (CannotReplace(target, app) is { } why)
        {
            throw new InvalidOperationException(why);
        }

        if (seen != null && ChangeBackups.Stamp(target) != seen)
        {
            throw new SyncConflictException($"{target} changed on disk after this page opened. Nothing was replaced.");
        }

        var when = now?.Invoke() ?? DateTime.Now;
        var what = "Skill · " + Summary(ReplaceFiles(target, source));
        var folder = ChangeBackups.NewFolder(backups, ChangeKind.Sync, when);
        var copy = ChangeBackups.Keep(target, folder, 1);
        try
        {
            ChangeBackups.PutFolder(source, target);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            throw new IOException($"The new copy could not be put in place: {e.Message} The old folder is in {folder}: Settings › History puts it back.", e);
        }
        finally
        {
            // saved even when the swap failed half way, so Restore can put the old folder back
            ChangeBackups.Save(new ChangeRecord(when, app.Name, item, what, [new ChangeEntry(target, copy, ChangeBackups.Stamp(target), true)]) { Kind = ChangeKind.Sync, Folder = folder });
        }

        return folder;
    }
}
