// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace AiStackprint.Services;

public static partial class ChangeBackups
{
    /// <summary>Every change with a record, newest first. A folder whose record cannot be read is left out (its files stay where they are).</summary>
    public static IReadOnlyList<ChangeRecord> List(string backups)
    {
        var found = new List<ChangeRecord>();
        if (!Directory.Exists(backups))
        {
            return found;
        }

        foreach (var dir in Directory.EnumerateDirectories(backups))
        {
            try
            {
                if (ManifestIn(dir) is { } file && JsonSerializer.Deserialize<ChangeRecord>(File.ReadAllText(file)) is { Entries: not null } r)
                {
                    found.Add(r with { Folder = dir });
                }
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException)
            {
                // a broken record: that change is not offered
            }
        }

        return [.. found.OrderByDescending(r => r.When)];
    }

    /// <summary>
    /// Backups kept before records existed, newest first: <c>configs/&lt;time&gt;/</c> (saved configs), <c>skills/&lt;time&gt;/</c> (removed skills) and any other
    /// folder with no record (<c>update-…</c>, <c>import-…</c>). Where they came from was not recorded, so they cannot be restored from the app. Files directly in
    /// the backups folder (the app's own copies of its data files) are not listed.
    /// </summary>
    public static IReadOnlyList<OlderBackup> Older(string backups)
    {
        var found = new List<OlderBackup>();
        if (!Directory.Exists(backups))
        {
            return found;
        }

        foreach (var (sub, kind) in new[] { ("configs", ChangeKind.Config), ("skills", ChangeKind.SkillRemove) })
        {
            var parent = Path.Combine(backups, sub);
            if (Directory.Exists(parent))
            {
                found.AddRange(Directory.EnumerateDirectories(parent).Select(d => Old(d, kind)).OfType<OlderBackup>());
            }
        }

        foreach (var dir in Directory.EnumerateDirectories(backups))
        {
            var name = Path.GetFileName(dir);
            if (name is not ("configs" or "skills") && ManifestIn(dir) == null && Old(dir, KindOf(name)) is { } old)
            {
                found.Add(old);
            }
        }

        return [.. found.OrderByDescending(o => o.When)];
    }

    /// <summary>The size of everything in the backups folder, in bytes (linked folders skipped).</summary>
    public static long Size(string backups) => Directory.Exists(backups) ? Directory.EnumerateFiles(backups, "*", _all).Sum(f => new FileInfo(f).Length) : 0;

    private static string? ManifestIn(string dir) => new[] { Manifest, OldManifest }.Select(m => Path.Combine(dir, m)).FirstOrDefault(File.Exists);

    /// <summary>An older backup folder: its time from its name (else when it was made) and what it holds; null when it is empty.</summary>
    private static OlderBackup? Old(string dir, string kind)
    {
        var names = Directory.EnumerateFileSystemEntries(dir).Select(Path.GetFileName).OfType<string>().Order(StringComparer.OrdinalIgnoreCase).ToList();
        if (names.Count == 0)
        {
            return null;
        }

        var m = _time.Match(Path.GetFileName(dir));
        var when = m.Success && DateTime.TryParseExact(m.Value, "yyyyMMdd-HHmmss", CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out var t) ? t : Directory.GetCreationTime(dir);
        return new OlderBackup(when, kind, string.Join(", ", names), dir);
    }

    /// <summary>The kind a folder name starts with ("update-20261210-…" is a skill update, as earlier versions named it).</summary>
    private static string KindOf(string name)
    {
        var prefix = _time.Match(name) is { Success: true } m ? name[..m.Index].TrimEnd('-') : name;
        return prefix == "update" ? ChangeKind.SkillUpdate : prefix;
    }

    private static readonly Regex _time = new(@"\d{8}-\d{6}", RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1));
}
