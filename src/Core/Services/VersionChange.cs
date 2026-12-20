// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>Going back to an earlier AI Stackprint release: which versions can be chosen, and the copy of your settings made before.</summary>
public static class VersionChange
{
    /// <summary>The versions below <paramref name="current"/>, newest first, each once.</summary>
    public static IReadOnlyList<Version> Earlier(IEnumerable<Version> listed, Version current) =>
        [.. listed.Select(v => new Version(v.Major, Math.Max(v.Minor, 0), Math.Max(v.Build, 0))).Distinct().Where(v => v < current).OrderByDescending(v => v)];

    /// <summary>
    /// Copies settings.json and state.json to a new folder in backups and records it (Settings › History), before an older version is installed: the older one
    /// ignores keys it does not know, and the copy keeps them. Returns the folder; null when there was nothing to copy or it could not be written.
    /// </summary>
    public static string? Backup(string from, string to, DateTime when, string? backups = null, IEnumerable<string>? files = null)
    {
        try
        {
            var folder = ChangeBackups.NewFolder(backups ?? DataFolder.Backups, ChangeKind.VersionChange, when);
            var entries = new List<ChangeEntry>();
            foreach (var path in files ?? [SettingsStore.File, StateStore.File])
            {
                if (File.Exists(path) && ChangeBackups.Keep(path, folder, entries.Count + 1) is { } copy)
                {
                    entries.Add(new ChangeEntry(path, copy, ChangeBackups.Stamp(path)));
                }
            }

            return entries.Count > 0 && ChangeBackups.Record(folder, ChangeKind.VersionChange, new ChangeNote("AI Stackprint", $"{from} → {to}", $"Went back from {from} to {to}"), when, entries) ? folder : null;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }
}
