// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Text.Json;
using System.Text.RegularExpressions;

using AiStackprint.Models;

namespace AiStackprint.Services;

/// <summary>
/// Removes MCP servers of the user's from their app (Health › Review…): with the app's own command where it has one (Claude Code rewrites its file while it runs, Codex keeps
/// a TOML file), else by taking their lines out of the JSON file, as <see cref="HookRemoval"/> does. The file is copied to the backups folder first either way.
/// A plugin's server, and one in a file others share or the organization's, is not removed here.
/// </summary>
public static partial class ServerRemoval
{
    public enum Way
    {
        None,
        Command,
        Lines
    }

    /// <summary>What taking servers out of a file does to it.</summary>
    public sealed record Change(string Path, string NewText, ConfigEditor.Stamp Stamp, IReadOnlyList<RemovalPreview.Line> Lines, int Removed);

    [GeneratedRegex(@"^[A-Za-z0-9_][A-Za-z0-9._\-]*$")]
    private static partial Regex ServerName();

    /// <summary>In a file of the user's: at User level, or kept per project in the user's file.</summary>
    public static bool Yours(McpServer s) => s.Plugin == null && (s.Level == "User" || s.LevelLabel == McpServers.InUserFile);

    public static Way WayOf(McpServer s, AppDefinition? d)
    {
        if (d == null || !Yours(s) || s.Kind != "MCP")
        {
            return Way.None;
        }

        if (d.ServerCommands is { Remove.Count: > 0 } c && Same(c.File, s.File))
        {
            return ServerName().IsMatch(s.Name) && (s.Project == null || Directory.Exists(s.Project)) ? Way.Command : Way.None;
        }

        return s.Project == null && Path.GetExtension(s.File).ToLowerInvariant() is ".json" or ".jsonc" && !d.Configs.Exists(f => f.AppWritten && Same(f.Path, s.File)) ? Way.Lines : Way.None;
    }

    /// <summary>The app's command for it. Only for one <see cref="WayOf"/> gives <see cref="Way.Command"/>: its name holds nothing but letters, digits, dots, dashes and underscores.</summary>
    public static List<string> Command(McpServer s, AppDefinition d) => WayOf(s, d) == Way.Command
        ? [.. d.ServerCommands!.Remove.Select(a => a.Replace("{server}", s.Name).Replace("{scope}", s.Project == null ? "user" : "local"))]
        : throw new InvalidOperationException("No command removes " + s.Name);

    /// <summary>
    /// Copies the file, runs the command and reads the file again: a command that ends well but leaves the server there did not remove it (the app may use another folder).
    /// Recorded for History when it is gone.
    /// </summary>
    public static async Task<(int Code, Phrase Output)> Run(McpServer s, AppDefinition d, Func<List<string>, string?, Task<(int Code, Phrase Output)>>? run = null, string? backups = null)
    {
        var command = Command(s, d);
        var when = DateTime.Now;
        var folder = ChangeBackups.NewFolder(backups ?? DataFolder.Backups, ChangeKind.ServerRemove, when);
        var done = false;
        try
        {
            var copy = ChangeBackups.Keep(s.File, folder, 1);
            var (code, output) = await (run ?? PluginManager.Run)(command, s.Project).ConfigureAwait(false);
            if (code != 0)
            {
                return (code, output);
            }

            if (McpServers.InFile(s.File).Exists(o => o.Name == s.Name && o.Project == s.Project))
            {
                return (-1, Phrase.Lines(output, Phrase.Of("servers.remove.still", ("server", s.Name), ("file", s.File))));
            }

            done = true;
            ChangeBackups.Record(folder, ChangeKind.ServerRemove, new ChangeNote(d.Name, s.Name, string.Join(' ', command)), when, [new ChangeEntry(s.File, copy, ChangeBackups.Stamp(s.File))], command);
            return (code, output);
        }
        finally
        {
            if (!done)
            {
                ChangeBackups.Delete(folder);   // nothing changed: its copy is not a backup of anything
            }
        }
    }

    /// <summary>The file as it is now, to plan with <see cref="Plan"/>.</summary>
    public static (string Text, ConfigEditor.Stamp Stamp) Read(string path) => ConfigEditor.CanEdit(path)
        ? ConfigEditor.Read(path)
        : throw new SaidException(Phrase.Of("health.fix.tooLarge", ("file", Path.GetFileName(path))));

    /// <summary>The file without these servers; null when one of them is not there any more, or is there twice.</summary>
    public static Change? Plan(string path, string text, ConfigEditor.Stamp stamp, IReadOnlyList<McpServer> servers)
    {
        using var doc = JsonDocument.Parse(text, ConfigJson.Jsonc);
        var places = new List<int[]>();
        foreach (var s in servers)
        {
            if (Find(doc.RootElement, s) is not [var place])
            {
                return null;
            }

            places.Add(place);
        }

        var steps = new List<JsonTextEdit.Removal>();
        foreach (var place in places.OrderByDescending(p => p[0]).ThenByDescending(p => p[1]))   // from the end: the places before stay right
        {
            steps.Add(JsonTextEdit.Remove(steps.Count == 0 ? text : steps[^1].Text, place));
        }

        var (lines, removed) = RemovalPreview.Of(text, steps);
        return new(path, steps.Count == 0 ? text : steps[^1].Text, stamp, lines, removed);
    }

    /// <summary>Saves it; returns the backup's path.</summary>
    public static string Apply(Change change, IReadOnlyList<McpServer> servers, string app, string? backups = null) =>
        ConfigEditor.Save(change.Path, change.NewText, change.Stamp,
            new ChangeNote(app, Path.GetFileName(change.Path), $"Removed the server{(servers.Count == 1 ? "" : "s")} {string.Join(", ", servers.Select(s => s.Name))} (Health › Review…)"), backups);

    private static List<int[]> Find(JsonElement root, McpServer s) => root.ValueKind != JsonValueKind.Object ? [] :
        [.. root.EnumerateObject().Index().Where(k => McpServers._keys.Contains(k.Item.Name) && k.Item.Value.ValueKind == JsonValueKind.Object)
            .SelectMany(k => k.Item.Value.EnumerateObject().Index().Where(p => p.Item.Name == s.Name && Fingerprint.Text(p.Item.Value.GetRawText()) == s.Fingerprint).Select(p => new[] { k.Index, p.Index }))];

    private static bool Same(string path, string file) =>
        string.Equals(PathUtil.Expand(path), file.Replace('/', Path.DirectorySeparatorChar), OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal);
}
