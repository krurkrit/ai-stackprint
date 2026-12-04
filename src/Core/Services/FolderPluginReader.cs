// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;

namespace AiStackprint.Services;

/// <summary>
/// A folder of plugin or extension folders, each with a manifest (<see cref="PluginManifests"/>): Gemini and Qwen extensions,
/// Copilot CLI and Cursor plugins, Claude Desktop extensions, OpenClaw, Hermes and Zed. Plugin folders may sit up to
/// <see cref="PluginSource.Depth"/> levels down (marketplace/name); of several copies of one plugin the highest version, then the newest, is listed.
/// </summary>
internal sealed class FolderPluginReader : IPluginReader
{
    public string Format => "folders";

    public void Read(string path, PluginContext ctx, List<Item> rows)
    {
        if (!Directory.Exists(path))
        {
            return;
        }

        var manifests = ctx.Source?.Manifests is { Count: > 0 } m ? m : PluginManifests.Known;
        var found = new List<string>();
        void Walk(string dir, int depth)
        {
            foreach (var d in Directory.EnumerateDirectories(dir).Where(d => !Path.GetFileName(d).StartsWith('.')))
            {
                if (PluginManifests.Find(d, manifests) != null)
                {
                    found.Add(d);
                }
                else if (depth > 1)
                {
                    Walk(d, depth - 1);
                }
            }
        }

        try
        {
            Walk(path, Math.Max(1, ctx.Source?.Depth ?? 1));
            var added = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var read = found.Select(d => (Dir: d, Manifest: PluginManifests.Read(d, manifests)))
                .OrderByDescending(p => Version.TryParse(p.Manifest.Version, out var v) ? v : new Version()).ThenByDescending(p => Directory.GetLastWriteTimeUtc(p.Dir));
            foreach (var (d, m2) in read)
            {
                if (added.Add(m2.Name ?? Path.GetFileName(d)))   // an older cached copy of the same plugin: skipped
                {
                    PluginManifests.Add(rows, ctx, d, null, manifests, null, false, null, m2);
                }
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
    }
}
