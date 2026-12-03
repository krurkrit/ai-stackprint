// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

using AiStackprint.Models;

namespace AiStackprint.Services;

/// <summary>
/// What the last scan found: the items, apps, Health findings, servers, hooks and permissions. Saved to cache/scan-result.json after every scan, so the next start
/// shows the dashboard at once and checks it with a scan after it shows. Used only when the same program build saved it for the same apps, projects and settings
/// (<see cref="Key()"/>); a missing, damaged or other file only means the start waits for the scan as before. Names, paths and findings, as the pages show them.
/// </summary>
public sealed record ScanSnapshot(List<Item> Items, List<AppInfo> Apps, List<HealthIssue> Issues, List<McpServer> Mcp, List<Hook> Hooks, List<Permission> Permissions)
{
    /// <param name="Item">The issue's item as its place in the items (the issue is kept without it); -1: none, or kept with the issue.</param>
    internal sealed record StoredIssue(HealthIssue Issue, int Item);

    /// <param name="Made">The key it was saved under.</param>
    internal sealed record Stored(string Made, List<Item> Items, List<AppInfo> Apps, List<StoredIssue> Issues, List<McpServer> Mcp, List<Hook> Hooks, List<Permission> Permissions);

    private static Task<(string Path, string Key, Stored? Read)>? _early;

    public static string File => Path.Combine(DataFolder.Cache, "scan-result.json");

    /// <summary>
    /// The program build (its version and the build's id: a new build may read files differently) and the files that decide what a scan reads: settings.json
    /// (visible apps and every other setting), your apps.json and projects.json. From the files, not what was read from them, so it is known before they are.
    /// </summary>
    public static string Key() => Key([SettingsStore.File, AppCatalog.UserFile, ProjectStore.File]);

    internal static string Key(IEnumerable<string> files)
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        hash.AppendData(Encoding.UTF8.GetBytes($"{UpdateCheck.Label}|{typeof(ScanSnapshot).Assembly.ManifestModule.ModuleVersionId}|"));
        foreach (var f in files)
        {
            byte[]? bytes;
            try { bytes = System.IO.File.ReadAllBytes(f); }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { bytes = null; }   // none: the defaults (not the same as an empty file)
            hash.AppendData(BitConverter.GetBytes(bytes?.Length ?? -1));
            hash.AppendData(bytes ?? []);
        }

        return Convert.ToHexString(hash.GetHashAndReset());
    }

    /// <summary>Starts reading the saved scan and working out the key at once (the program's start, before the window is built); <see cref="Load()"/> takes what they found.</summary>
    public static void Preload()
    {
        var path = File;
        _early = Task.Run(() => (path, Key(), Read(path)));
    }

    private static Stored? Read(string path)
    {
        try
        {
            using var f = System.IO.File.OpenRead(path);
            return JsonSerializer.Deserialize(f, ScanSnapshotJson.Default.Stored);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException or NotSupportedException) { return null; }   // none yet or unreadable: the start scans first, as before
    }

    /// <summary>The saved scan when it was saved for the current files (<see cref="Key()"/>); else null.</summary>
    public static ScanSnapshot? Load()
    {
        var early = Interlocked.Exchange(ref _early, null);
        return early != null && early.Result.Path == File ? Of(early.Result.Read, early.Result.Key) : Load(Key(), null);
    }

    /// <summary>The saved scan when it was saved with this <paramref name="key"/>; else null.</summary>
    public static ScanSnapshot? Load(string key, string? file) => Of(Read(file ?? File), key);

    private static ScanSnapshot? Of(Stored? s, string key)
    {
        if (s?.Made != key || s.Items == null || s.Apps == null)
        {
            return null;
        }

        var issues = (s.Issues ?? []).Select(i => i.Item >= 0 && i.Item < s.Items.Count ? i.Issue with { Item = s.Items[i.Item] } : i.Issue).ToList();
        return new(s.Items, s.Apps, issues, s.Mcp ?? [], s.Hooks ?? [], s.Permissions ?? []);
    }

    /// <summary>Saves the scan for the current files (<see cref="Key()"/>); true when it differs from what was saved.</summary>
    public static bool Save(ScanSnapshot scan) => Save(Key(), scan, null);

    /// <summary>Saves the scan under <paramref name="key"/>; true when it differs from what was saved (false: the same scan, the file is not written again).</summary>
    public static bool Save(string key, ScanSnapshot scan, string? file = null)
    {
        var path = file ?? File;
        var at = new Dictionary<Item, int>(ReferenceEqualityComparer.Instance);
        for (var i = 0; i < scan.Items.Count; i++)
        {
            at.TryAdd(scan.Items[i], i);
        }

        var issues = scan.Issues.Select(i => i.Item is { } item && at.TryGetValue(item, out var n) ? new StoredIssue(i with { Item = null }, n) : new StoredIssue(i, -1)).ToList();
        var text = JsonSerializer.Serialize(new Stored(key, scan.Items, scan.Apps, issues, scan.Mcp, scan.Hooks, scan.Permissions), ScanSnapshotJson.Default.Stored);
        try
        {
            if (System.IO.File.Exists(path) && System.IO.File.ReadAllText(path) == text)
            {
                return false;
            }

            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            var tmp = path + ".tmp";
            System.IO.File.WriteAllText(tmp, text);
            System.IO.File.Move(tmp, path, true);   // a run that stops mid-write leaves the old file, not half of one
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }   // only a slower next start
        return true;
    }
}

/// <summary>Reads and writes scan-result.json with code made at build time: no type inspection on the start's path.</summary>
[JsonSerializable(typeof(ScanSnapshot.Stored))]
internal sealed partial class ScanSnapshotJson : JsonSerializerContext;
