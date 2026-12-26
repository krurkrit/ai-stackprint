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
    public static Phrase? CannotReplace(string target, AppDefinition app)
    {
        if (!Directory.Exists(target))
        {
            return Phrase.Of("sync.not.gone");
        }

        if (new DirectoryInfo(target).LinkTarget is { } link)
        {
            return Phrase.Of("sync.not.link", ("path", link));
        }

        if (!File.Exists(Path.Combine(target, "SKILL.md")))
        {
            return Phrase.Of("sync.not.noFile");
        }

        var roots = app.Skills.Where(r => r.Level == "User" && r.Layout == "skill-folders" && !r.Bundled && PathUtil.OsMatches(r.Os)).Select(r => PathUtil.Expand(r.Path))
            .Concat(app.SharedSkills is { } shared ? [PathUtil.Expand(shared)] : []);
        var parent = Path.GetFullPath(Path.GetDirectoryName(Path.GetFullPath(target))!).TrimEnd('/', '\\');
        if (!roots.Any(r => string.Equals(Path.GetFullPath(r).TrimEnd('/', '\\'), parent, StringComparison.OrdinalIgnoreCase)))
        {
            return Phrase.Of("sync.not.elsewhere", ("app", app.Name));
        }

        return Directory.EnumerateDirectories(target, "*", new EnumerationOptions { RecurseSubdirectories = true, AttributesToSkip = 0, IgnoreInaccessible = true })
            .FirstOrDefault(d => new DirectoryInfo(d).LinkTarget != null) is { } inner
            ? Phrase.Of("sync.not.holdsLink", ("path", Path.GetRelativePath(target, inner))) : null;
    }

    /// <summary>What replacing <paramref name="target"/> with <paramref name="source"/> does to each file: changed (replaced), only in the target (removed), only in the source (added).</summary>
    public static IReadOnlyList<SetupFile> ReplaceFiles(string target, string source) => [.. SetupFiles.Compare(target, source).Where(f => f.State != SetupFileState.Same)];

    /// <summary>"2 changed, 1 added, 1 removed" for <see cref="ReplaceFiles"/>.</summary>
    public static Phrase Summary(IReadOnlyList<SetupFile> files)
    {
        int Count(SetupFileState s) => files.Count(f => f.State == s);
        var (changed, added, removed) = (Count(SetupFileState.Changed), Count(SetupFileState.OnlyRight), Count(SetupFileState.OnlyLeft));
        var parts = new List<Phrase>();
        if (changed > 0)
        {
            parts.Add(Phrase.Of("sync.count.changed", ("count", changed)));
        }

        if (added > 0)
        {
            parts.Add(Phrase.Of("sync.count.added", ("count", added)));
        }

        if (removed > 0)
        {
            parts.Add(Phrase.Of("sync.count.removed", ("count", removed)));
        }

        return parts.Count == 0 ? Phrase.Of("sync.count.none") : Phrase.List(parts);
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
            throw new SaidException(Phrase.Of("sync.not.sourceNoFile"));
        }

        if (CannotReplace(target, app) is { } why)
        {
            throw new SaidException(why);
        }

        if (seen != null && ChangeBackups.Stamp(target) != seen)
        {
            throw new SyncConflictException(Phrase.Of("sync.not.changed", ("path", target)));
        }

        var when = now?.Invoke() ?? DateTime.Now;
        var what = "Skill · " + Summary(ReplaceFiles(target, source)).English;
        var folder = ChangeBackups.NewFolder(backups, ChangeKind.Sync, when);
        var copy = ChangeBackups.Keep(target, folder, 1);
        try
        {
            ChangeBackups.PutFolder(source, target);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            throw new SaidException(Phrase.Of("sync.not.placed", ("error", e.Message), ("folder", folder)), e);
        }
        finally
        {
            // saved even when the swap failed half way, so Restore can put the old folder back
            ChangeBackups.Save(new ChangeRecord(when, app.Name, item, what, [new ChangeEntry(target, copy, ChangeBackups.Stamp(target), true)]) { Kind = ChangeKind.Sync, Folder = folder });
        }

        return folder;
    }
}
