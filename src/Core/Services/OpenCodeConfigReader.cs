// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Text.Json;

using AiStackprint.Models;

namespace AiStackprint.Services;

/// <summary>OpenCode npm plugins named in opencode.json(c): "plugin" or "plugins", each a package name ("name@1.2.0") or { "package": … }.</summary>
internal sealed class OpenCodeConfigReader : IPluginReader
{
    public string Format => "opencode-config";

    public void Read(string path, PluginContext ctx, List<Item> rows)
    {
        if (!File.Exists(path))
        {
            return;
        }

        try
        {
            using var doc = JsonDocument.Parse(File.ReadAllText(path), new JsonDocumentOptions
            {
                AllowTrailingCommas = true,
                CommentHandling = JsonCommentHandling.Skip
            });
            if (doc.RootElement.ValueKind != JsonValueKind.Object)
            {
                return;
            }

            foreach (var key in new[] { "plugin", "plugins" })
            {
                if (!doc.RootElement.TryGetProperty(key, out var list) || list.ValueKind != JsonValueKind.Array)
                {
                    continue;
                }

                foreach (var e in list.EnumerateArray())
                {
                    var spec = e.ValueKind == JsonValueKind.String ? e.GetString()
                        : e.ValueKind == JsonValueKind.Object && e.TryGetProperty("package", out var p) && p.ValueKind == JsonValueKind.String ? p.GetString() : null;
                    if (string.IsNullOrWhiteSpace(spec))
                    {
                        continue;
                    }

                    var at = spec.LastIndexOf('@');   // "@scope/name@1.2.0": the version follows the last @, never the first
                    var (name, version) = at > 0 ? (spec[..at], spec[(at + 1)..]) : (spec, null);
                    rows.Add(new Item("Plugin", name, "npm package named in " + Path.GetFileName(path), ctx.App.Name, ctx.Level, path)
                    {
                        App = ctx.App.Id,
                        Project = ctx.Project,
                        Version = version,
                        LevelLabel = ctx.Source?.Label
                    });
                }
            }
        }
        catch (Exception e) when (e is JsonException or IOException or UnauthorizedAccessException) { }
    }
}
