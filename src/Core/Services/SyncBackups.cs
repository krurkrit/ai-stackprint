// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace AiStackprint.Services;

/// <summary>
/// The backups Agents sync makes before it writes (<see cref="SetupSync.Write"/>, <see cref="SetupSync.Replace"/>): each <c>backups/sync-…</c> folder holds the old
/// copies and a manifest. <see cref="Restore"/> puts one back after copying what is there now to a new backup, so a restore is undone the same way; it is refused
/// when a copy changed since the write.
/// </summary>
public static class SyncBackups
{
    public const string Manifest = "sync.json";
    private const int MaxFiles = 500;
    private const long MaxHashed = 4L << 20;
    private static readonly JsonSerializerOptions _json = new() { WriteIndented = true };
    private static readonly EnumerationOptions _all = new() { RecurseSubdirectories = true, AttributesToSkip = FileAttributes.ReparsePoint, IgnoreInaccessible = true };

    /// <summary>A new, empty <c>sync-yyyyMMdd-HHmmss</c> folder under <paramref name="backups"/> (with -2, -3 … when that second is taken).</summary>
    public static string NewFolder(string backups, DateTime when)
    {
        var name = "sync-" + when.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture);
        var folder = Path.Combine(backups, name);
        var n = 1;
        while (Directory.Exists(folder))
        {
            folder = Path.Combine(backups, $"{name}-{++n}");
        }

        Directory.CreateDirectory(folder);
        return folder;
    }

    public static void Save(SyncBackup backup) => File.WriteAllText(Path.Combine(backup.Folder, Manifest), JsonSerializer.Serialize(backup, _json), new UTF8Encoding(false));

    /// <summary>Every backup with a manifest, newest first. A folder whose manifest cannot be read is left out.</summary>
    public static IReadOnlyList<SyncBackup> List(string backups)
    {
        var found = new List<SyncBackup>();
        if (!Directory.Exists(backups))
        {
            return found;
        }

        foreach (var dir in Directory.EnumerateDirectories(backups, "sync-*"))
        {
            try
            {
                var file = Path.Combine(dir, Manifest);
                if (File.Exists(file) && JsonSerializer.Deserialize<SyncBackup>(File.ReadAllText(file)) is { Entries: not null } b)
                {
                    found.Add(b with { Folder = dir });
                }
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException)
            {
                // a broken manifest: that backup is not offered, its files stay where they are
            }
        }

        return [.. found.OrderByDescending(b => b.When)];
    }

    /// <summary>
    /// A file's or folder's fingerprint (every file's path and content, hidden files too, linked folders skipped); null when it is not there. Past the first
    /// <see cref="MaxFiles"/> files, or for a file over <see cref="MaxHashed"/>, its size and write time stand in for its content.
    /// </summary>
    public static string? Stamp(string path)
    {
        if (File.Exists(path))
        {
            return Hash(path, true);
        }

        if (!Directory.Exists(path))
        {
            return null;
        }

        var sb = new StringBuilder();
        var n = 0;
        foreach (var f in Directory.EnumerateFiles(path, "*", _all).Select(f => (Rel: Path.GetRelativePath(path, f).Replace('\\', '/'), Full: f)).OrderBy(f => f.Rel, StringComparer.Ordinal))
        {
            sb.Append(f.Rel).Append(':').Append(Hash(f.Full, ++n <= MaxFiles)).Append('\n');
        }

        return Fingerprint.Text(sb.ToString());
    }

    private static string Hash(string file, bool content)
    {
        var info = new FileInfo(file);
        return content && info.Length <= MaxHashed ? Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(file))) : $"{info.Length}@{info.LastWriteTimeUtc.Ticks}";
    }

    /// <summary>Why <paramref name="backup"/> cannot be restored ("Changed since: edited 17 Dec 11:02"), or null when it can.</summary>
    public static string? Why(SyncBackup backup)
    {
        if (backup.Restored is { } done)
        {
            return $"Restored {Time(done)}";
        }

        foreach (var e in backup.Entries)
        {
            if (e.Copy != null && !File.Exists(Path.Combine(backup.Folder, e.Copy)) && !Directory.Exists(Path.Combine(backup.Folder, e.Copy)))
            {
                return "Its copy is missing from the backup folder";
            }

            if (Stamp(e.Path) != e.After)
            {
                return e.After != null && !File.Exists(e.Path) && !Directory.Exists(e.Path) ? $"Removed since: {e.Path}" : $"Changed since: edited {Time(Edited(e.Path))}";
            }
        }

        return null;
    }

    /// <summary>
    /// Puts <paramref name="backup"/> back: what is there now goes to a new backup first (returned), then each old copy replaces it, and a path that held nothing
    /// before is removed. Refused (an <see cref="IOException"/>) when <see cref="Why"/> gives a reason.
    /// </summary>
    public static string Restore(SyncBackup backup, string backups, Func<DateTime>? now = null)
    {
        if (Why(backup) is { } why)
        {
            throw new IOException(why + ". Nothing was restored.");
        }

        var when = now?.Invoke() ?? DateTime.Now;
        var undo = NewFolder(backups, when);
        var entries = new List<SyncBackupEntry>();
        var n = 0;
        foreach (var e in backup.Entries)
        {
            var copy = Keep(e.Path, undo, ++n);
            if (e.Copy == null)
            {
                Delete(e.Path);
            }
            else if (e.IsFolder)
            {
                PutFolder(Path.Combine(backup.Folder, e.Copy), e.Path);
            }
            else
            {
                Directory.CreateDirectory(Path.GetDirectoryName(e.Path)!);
                File.Copy(Path.Combine(backup.Folder, e.Copy), e.Path, true);
            }

            entries.Add(new SyncBackupEntry(e.Path, copy, Stamp(e.Path), e.IsFolder));
        }

        Save(new SyncBackup(when, backup.Apps, backup.Item, $"Before the restore of {Time(backup.When)}", entries) { Folder = undo });
        Save(backup with { Restored = when });
        return undo;
    }

    /// <summary>Copies what is at <paramref name="path"/> into <paramref name="folder"/>/<paramref name="n"/>/; returns the copy's relative path, or null when nothing is there.</summary>
    internal static string? Keep(string path, string folder, int n)
    {
        var rel = n.ToString(CultureInfo.InvariantCulture) + "/" + Path.GetFileName(path);
        var dest = Path.Combine(folder, n.ToString(CultureInfo.InvariantCulture), Path.GetFileName(path));
        if (Directory.Exists(path))
        {
            SkillManager.CopyDir(path, dest);
            return rel;
        }

        if (!File.Exists(path))
        {
            return null;
        }

        Directory.CreateDirectory(Path.GetDirectoryName(dest)!);
        File.Copy(path, dest);
        return rel;
    }

    /// <summary>
    /// Makes <paramref name="target"/> a copy of <paramref name="source"/>: copied beside it first (a hidden folder), then swapped in by renaming (the old one is
    /// renamed out of the way, then removed), so the name is free at once and the skill is missing only between two renames.
    /// </summary>
    internal static void PutFolder(string source, string target)
    {
        var parent = Path.GetDirectoryName(target)!;
        var next = Path.Combine(parent, "." + Path.GetFileName(target) + ".new");
        var old = Path.Combine(parent, "." + Path.GetFileName(target) + ".old");
        Delete(next);
        Delete(old);
        SkillManager.CopyDir(source, next);
        if (Directory.Exists(target))
        {
            Directory.Move(target, old);
        }

        Directory.Move(next, target);
        Delete(old);
    }

    /// <summary>Removes a file or a folder, read-only files too (git keeps its objects read-only).</summary>
    internal static void Delete(string path)
    {
        if (File.Exists(path))
        {
            File.SetAttributes(path, FileAttributes.Normal);
            File.Delete(path);
        }
        else if (Directory.Exists(path))
        {
            if (new DirectoryInfo(path).LinkTarget == null)
            {
                foreach (var f in Directory.EnumerateFiles(path, "*", _all))
                {
                    File.SetAttributes(f, FileAttributes.Normal);
                }
            }

            Directory.Delete(path, true);
        }
    }

    private static DateTime Edited(string path) => Directory.Exists(path)
        ? Directory.EnumerateFiles(path, "*", _all).Select(File.GetLastWriteTime).DefaultIfEmpty(Directory.GetLastWriteTime(path)).Max()
        : File.GetLastWriteTime(path);

    private static string Time(DateTime t) => t.ToString("d MMM HH:mm", CultureInfo.CurrentCulture);
}
