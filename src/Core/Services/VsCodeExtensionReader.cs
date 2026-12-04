// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Text.Json;
using System.Text.RegularExpressions;

using AiStackprint.Models;

namespace AiStackprint.Services;

/// <summary>
/// Editor extensions in VS Code's layout (Cursor, Windsurf, Kiro, Antigravity, Trae, Qoder): ~/.app/extensions/publisher.name-version
/// with a package.json. Folders listed in .obsolete are being removed; of several versions the highest is listed.
/// </summary>
internal sealed class VsCodeExtensionReader : IPluginReader
{
    private static readonly string[] _manifest = ["package.json"];

    public string Format => "vscode";

    public void Read(string path, PluginContext ctx, List<Item> rows)
    {
        if (!Directory.Exists(path))
        {
            return;
        }

        try
        {
            var obsolete = Obsolete(Path.Combine(path, ".obsolete"));
            var dirs = Directory.EnumerateDirectories(path)
                .Where(d => !Path.GetFileName(d).StartsWith('.') && !obsolete.Contains(Path.GetFileName(d)) && File.Exists(Path.Combine(d, "package.json")))
                .Select(d => (Dir: d, Id: Id(Path.GetFileName(d)), Version: VersionOf(Path.GetFileName(d))));
            foreach (var g in dirs.GroupBy(d => d.Id, StringComparer.OrdinalIgnoreCase))
            {
                PluginManifests.Add(rows, ctx, g.OrderByDescending(d => d.Version).First().Dir, null, _manifest, null, false, null, null);
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException) { }
    }

    /// <summary>publisher.name-1.2.3[-platform] → publisher.name.</summary>
    private static string Id(string folder) => Regex.Replace(folder, @"-\d+(\.\d+)*.*$", "");

    private static Version VersionOf(string folder) => Regex.Match(folder, @"-(\d+(?:\.\d+){1,3})") is { Success: true } m && Version.TryParse(m.Groups[1].Value, out var v) ? v : new Version();

    private static HashSet<string> Obsolete(string file)
    {
        if (!File.Exists(file))
        {
            return [];
        }

        using var doc = JsonDocument.Parse(File.ReadAllText(file));
        return doc.RootElement.ValueKind == JsonValueKind.Object ? [.. doc.RootElement.EnumerateObject().Select(p => p.Name)] : [];
    }
}
