// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;

namespace AiStackprint.Services;

/// <summary>OpenCode plugin files: each .js / .ts file, or package folder, in a plugins folder (~/.config/opencode/plugins, .opencode/plugins).</summary>
internal sealed class OpenCodeFileReader : IPluginReader
{
    private static readonly string[] _code = [".js", ".mjs", ".cjs", ".ts", ".mts"];
    private static readonly string[] _manifest = ["package.json"];

    public string Format => "opencode-files";

    public void Read(string path, PluginContext ctx, List<Item> rows)
    {
        if (!Directory.Exists(path))
        {
            return;
        }

        try
        {
            foreach (var f in Directory.EnumerateFiles(path).Where(f => _code.Contains(Path.GetExtension(f), StringComparer.OrdinalIgnoreCase)))
            {
                rows.Add(new Item("Plugin", Path.GetFileNameWithoutExtension(f), "", ctx.App.Name, ctx.Level, f)
                {
                    App = ctx.App.Id,
                    Project = ctx.Project,
                    LevelLabel = ctx.Source?.Label
                });
            }

            foreach (var d in Directory.EnumerateDirectories(path).Where(d => !Path.GetFileName(d).StartsWith('.')))
            {
                PluginManifests.Add(rows, ctx, d, null, _manifest, null, false, null, null);
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
    }
}
