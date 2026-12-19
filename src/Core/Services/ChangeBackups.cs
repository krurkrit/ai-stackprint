// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace AiStackprint.Services;

/// <summary>
/// What AI Stackprint changed, and the backups it kept: each change has a folder <c>backups/&lt;kind&gt;-yyyyMMdd-HHmmss</c> with the copies of what was there
/// before and a record (<see cref="ChangeRecord"/>, <c>change.json</c>). <see cref="Restore"/> puts one back after copying what is there now to a new folder, so a
/// restore is undone the same way; it is refused when what was written changed since. Records hold paths, times, sizes and stamps, never contents.
/// </summary>
public static partial class ChangeBackups
{
    public const string Manifest = "change.json";

    /// <summary>The record of Agents sync backups made before History existed (read, and updated when restored, as it is).</summary>
    public const string OldManifest = "sync.json";
    private const int MaxFiles = 500;
    private const long MaxHashed = 4L << 20;
    private static readonly JsonSerializerOptions _json = new() { WriteIndented = true };
    private static readonly EnumerationOptions _all = new() { RecurseSubdirectories = true, AttributesToSkip = FileAttributes.ReparsePoint, IgnoreInaccessible = true };

    /// <summary>A new, empty <c>&lt;kind&gt;-yyyyMMdd-HHmmss</c> folder under <paramref name="backups"/> (with -2, -3 … when that second is taken).</summary>
    public static string NewFolder(string backups, string kind, DateTime when)
    {
        var name = kind + "-" + when.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture);
        var folder = Path.Combine(backups, name);
        var n = 1;
        while (Directory.Exists(folder))
        {
            folder = Path.Combine(backups, $"{name}-{++n}");
        }

        Directory.CreateDirectory(folder);
        return folder;
    }

    /// <summary>Writes the record in its folder (into <see cref="OldManifest"/> when that is the one the folder has).</summary>
    public static void Save(ChangeRecord record)
    {
        var file = Path.Combine(record.Folder, Manifest);
        if (!File.Exists(file) && File.Exists(Path.Combine(record.Folder, OldManifest)))
        {
            file = Path.Combine(record.Folder, OldManifest);
        }

        File.WriteAllText(file, JsonSerializer.Serialize(record, _json), new UTF8Encoding(false));
    }

    /// <summary>
    /// Writes the record of a change into <paramref name="folder"/>, which holds its copies (see <see cref="Keep"/>). False when it could not be written: the change
    /// stands, and its copies stay in the folder (listed with the older backups).
    /// </summary>
    public static bool Record(string folder, string kind, ChangeNote note, DateTime when, IReadOnlyList<ChangeEntry> entries, IReadOnlyList<string>? command = null)
    {
        try
        {
            Save(new ChangeRecord(when, note.App, note.Item, note.What, entries) { Kind = kind, Command = command, Folder = folder });
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    /// <summary>
    /// Writes the record of a change that kept no copy in a new folder: a file or skill created (<paramref name="entries"/> with no copy: a restore removes it), or a
    /// tool's own command run, or files moved to the Recycle Bin (no entries: nothing to restore). False when it could not be written; the change stands.
    /// </summary>
    public static bool Note(string backups, string kind, ChangeNote note, DateTime when, IReadOnlyList<ChangeEntry>? entries = null, IReadOnlyList<string>? command = null)
    {
        try
        {
            return Record(NewFolder(backups, kind, when), kind, note, when, entries ?? [], command);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return false;
        }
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

    private static bool Exists(string path) => File.Exists(path) || Directory.Exists(path);

    private static DateTime Edited(string path) => Directory.Exists(path)
        ? Directory.EnumerateFiles(path, "*", _all).Select(File.GetLastWriteTime).DefaultIfEmpty(Directory.GetLastWriteTime(path)).Max()
        : File.GetLastWriteTime(path);

    private static string Time(DateTime t) => t.ToString("d MMM HH:mm", CultureInfo.CurrentCulture);
}
