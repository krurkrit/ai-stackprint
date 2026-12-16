// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Text;

using AiStackprint.Models;

namespace AiStackprint.Services;

/// <summary>
/// Agents sync, read only: which instruction file, skills and servers one app has that another lacks or has differently, at one level (User, or one
/// project). It reads the real files, so it cannot drift from them; nothing is written. Two copies are the same when their content hashes are (line endings and
/// trailing spaces do not count). Skills by name (the whole folder), servers by name (their definition, as <see cref="McpServer.Fingerprint"/>).
/// </summary>
public static class SetupCompare
{
    public const string Instructions = "Instructions", Skills = "Skills", Servers = "MCP servers";
    private const long MaxText = 1 << 20;

    /// <param name="project">The project folder; null: User level.</param>
    /// <param name="reference">The app whose copy the others are compared with; null: the most common copy. A row the reference app has no copy of falls back to the most common.</param>
    public static SetupGrid Build(IReadOnlyList<Item> items, IReadOnlyList<McpServer> servers, IReadOnlyList<AppDefinition> defs, IReadOnlySet<string> installed, string? project, string? reference = null)
    {
        var apps = defs.Where(d => installed.Contains(d.Id)).ToList();
        var columns = new Dictionary<string, IReadOnlyList<string>>();
        var rows = new List<SetupRow>();
        var level = project == null ? "User" : "Project";

        var ins = apps.Where(d => d.Configs.Any(c => c.Kind == "instructions" && c.Level == level && Path.HasExtension(c.Path))).Select(d => d.Id).ToList();
        columns[Instructions] = ins;
        var files = ins.ToDictionary(id => id, id => items.FirstOrDefault(i => i.Kind == "Config" && i.App == id && i.Description == "Instructions" && At(i, level, project) && File.Exists(i.Path)));
        if (files.Values.Any(f => f != null))
        {
            rows.Add(Row(Instructions, project == null ? "Global instructions" : "Project instructions", ins, id => files[id] is { } f ? Entry(f.Path, TextHash(f.Path)) : null, reference));
        }

        var sk = apps.Where(d => d.Skills.Any(s => s.Level == level)).Select(d => d.Id).ToList();
        columns[Skills] = sk;
        // An app also has what lies in the shared folder it reads (AppDefinition.SharedSkills), unless it has its own copy
        var shared = apps.Where(d => project == null && d.SharedSkills != null).ToDictionary(d => d.Id, d => PathUtil.Expand(d.SharedSkills!));
        bool Reads(string id, Item i) => shared.TryGetValue(id, out var root) && string.Equals(Path.GetFullPath(Path.GetDirectoryName(Folder(i.Path))!), Path.GetFullPath(root), StringComparison.OrdinalIgnoreCase);
        var skills = items.Where(i => i.Kind == "Skill" && i.Plugin == null && !i.Bundled && At(i, level, project) && (sk.Contains(i.App) || sk.Any(id => Reads(id, i))))
            .GroupBy(i => i.Name, StringComparer.OrdinalIgnoreCase).OrderBy(g => g.Key, StringComparer.OrdinalIgnoreCase);
        foreach (var g in skills)
        {
            rows.Add(Row(Skills, g.Key, sk, id => (g.FirstOrDefault(i => i.App == id) ?? g.FirstOrDefault(i => Reads(id, i))) is { } i ? Entry(Folder(i.Path), Fingerprint.Of(i)) : null, reference));
        }

        var mine = servers.Where(s => s.Kind == "MCP" && s.Plugin == null && (project == null ? s.Level == "User" && s.Project == null : s.Project == project)).ToList();
        var sv = apps.Where(d => d.Configs.Any(c => c.Kind == "mcp" && c.Level == level) || mine.Any(s => s.Apps.Contains(d.Id))).Select(d => d.Id).ToList();
        columns[Servers] = sv;
        foreach (var g in mine.GroupBy(s => s.Name, StringComparer.OrdinalIgnoreCase).OrderBy(g => g.Key, StringComparer.OrdinalIgnoreCase))
        {
            rows.Add(Row(Servers, g.Key, sv, id => g.FirstOrDefault(s => s.Apps.Contains(id)) is { } s ? new SetupEntry(SyncCell.Same, s.File, s.Fingerprint, s.What) : null, reference));
        }

        return new SetupGrid(columns, rows);
    }

    private static bool At(Item i, string level, string? project) => i.Level == level && (project == null || string.Equals(i.Project, project, StringComparison.OrdinalIgnoreCase));

    /// <summary>A skill's folder: the item's path is its SKILL.md.</summary>
    private static string Folder(string path) => Directory.Exists(path) ? path : Path.GetDirectoryName(path) ?? path;

    private static SetupEntry? Entry(string path, string? hash) => hash == null ? null : new SetupEntry(SyncCell.Same, path, hash);

    private static SetupRow Row(string kind, string name, IReadOnlyList<string> columns, Func<string, SetupEntry?> find, string? reference)
    {
        var found = columns.ToDictionary(id => id, find);
        var groups = found.Where(f => f.Value != null).GroupBy(f => f.Value!.Fingerprint)
            .Select(g => (Apps: g.Select(f => f.Key).ToList(), First: g.First().Value!, Edited: g.Max(f => Stamp(f.Value!.Path))))
            .OrderByDescending(g => g.Apps.Count).ThenByDescending(g => g.Edited).ToList();
        // One copy everywhere, or one clearly the most common: that one is "same" and the rest differ. A tie has no "same": every copy differs.
        var settled = groups.Count == 1 || (groups.Count > 1 && groups[0].Apps.Count > groups[1].Apps.Count);
        // A chosen reference app that has the item: its copy is A and "same" is "like the reference"
        var chosen = reference != null && found.TryGetValue(reference, out var own) && own != null ? groups.FindIndex(g => g.Apps.Contains(reference)) : -1;
        if (chosen > 0)
        {
            groups.Insert(0, groups[chosen]);
            groups.RemoveAt(chosen + 1);
        }

        settled |= chosen >= 0;
        var cells = columns.ToDictionary(id => id, id =>
        {
            if (found[id] is not { } e)
            {
                return new SetupEntry(SyncCell.Missing);
            }

            var v = groups.FindIndex(g => g.Apps.Contains(id));
            return e with { State = groups.Count == 1 || (settled && v == 0) ? SyncCell.Same : SyncCell.Differs, Version = v };
        });
        return new SetupRow(kind, name, cells, [.. groups.Select(g => new SetupVersion(g.First.Fingerprint!, g.Apps, g.First.Path!, g.First.Text, g.Edited))], chosen >= 0 ? reference : null);
    }

    /// <summary>
    /// When a copy was last edited: a file's own time; for a skill's folder the newest of its files (a folder's own time changes only
    /// when a file is added or removed, not when SKILL.md is edited).
    /// </summary>
    internal static DateTime Stamp(string? path)
    {
        try
        {
            if (path == null)
            {
                return default;
            }

            if (File.Exists(path))
            {
                return File.GetLastWriteTimeUtc(path);
            }

            var files = SkillManager.Files(path).Select(f => File.GetLastWriteTimeUtc(Path.Combine(path, f))).ToList();
            return files.Count > 0 ? files.Max() : Directory.GetLastWriteTimeUtc(path);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return default;
        }
    }

    /// <summary>Hash of a text file without its line endings and trailing spaces; null when unreadable or over 1 MB.</summary>
    public static string? TextHash(string path)
    {
        try
        {
            return new FileInfo(path).Length > MaxText ? null : Fingerprint.Text(Normal(File.ReadAllText(path, Encoding.UTF8)));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    internal static string Normal(string text) => string.Join('\n', text.Replace("\r\n", "\n").Split('\n').Select(l => l.TrimEnd()).Append("").Reverse().SkipWhile(l => l.Length == 0).Reverse());
}
