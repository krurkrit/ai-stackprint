// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

public static partial class ChangeBackups
{
    /// <summary>Why <paramref name="record"/> cannot be restored ("Changed since: edited 17 Dec 11:02"), or null when it can.</summary>
    public static Phrase? Why(ChangeRecord record)
    {
        if (record.Restored is { } done)
        {
            return Phrase.Of("history.why.restored", ("time", Phrase.Date(done, "date.dayMonthTime")));
        }

        if (record.Kind == ChangeKind.Trash)
        {
            return Phrase.Of(OperatingSystem.IsWindows() ? "history.why.recycleBin" : "history.why.trash");
        }

        if (record.Entries.Count == 0)
        {
            return Phrase.Of("history.why.noBackup");
        }

        foreach (var e in record.Entries)
        {
            if (e.Copy != null && !Exists(Path.Combine(record.Folder, e.Copy)))
            {
                return Phrase.Of("history.why.missing");
            }

            var now = Stamp(e.Path);
            if (now == e.After)
            {
                continue;
            }

            if (e.After == null)
            {
                return record.Kind == ChangeKind.SkillRemove ? Phrase.Of("history.why.skillThere", ("name", record.Item)) : Phrase.Of("history.why.fileThere", ("file", Path.GetFileName(e.Path)));
            }

            return now == null ? Phrase.Of("history.why.removed", ("path", e.Path)) : Phrase.Of("history.why.changed", ("time", Phrase.Date(Edited(e.Path), "date.dayMonthTime")));
        }

        return null;
    }

    /// <summary>
    /// Puts <paramref name="record"/> back: what is there now goes to a new <c>restore-…</c> folder first (returned), then each old copy replaces it, and a path
    /// that held nothing before is removed. Refused (an <see cref="IOException"/>) when <see cref="Why"/> gives a reason, so nothing is touched.
    /// </summary>
    public static string Restore(ChangeRecord record, string backups, Func<DateTime>? now = null)
    {
        if (Why(record) is { } why)
        {
            throw new SaidException(Phrase.Of("history.why.refused", ("why", why)));
        }

        var when = now?.Invoke() ?? DateTime.Now;
        var undo = NewFolder(backups, ChangeKind.Restore, when);
        var entries = new List<ChangeEntry>();
        var n = 0;
        foreach (var e in record.Entries)
        {
            var copy = Keep(e.Path, undo, ++n);
            if (e.Copy == null)
            {
                Delete(e.Path);
            }
            else if (e.IsFolder)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(e.Path)!);
                PutFolder(Path.Combine(record.Folder, e.Copy), e.Path);
            }
            else
            {
                Directory.CreateDirectory(Path.GetDirectoryName(e.Path)!);
                File.Copy(Path.Combine(record.Folder, e.Copy), e.Path, true);
            }

            entries.Add(new ChangeEntry(e.Path, copy, Stamp(e.Path), e.IsFolder));
        }

        Save(new ChangeRecord(when, record.Apps, record.Item, $"Put back the copy from {Time(record.When)}", entries) { Kind = ChangeKind.Restore, Folder = undo });
        Save(record with { Restored = when });
        return undo;
    }
}
