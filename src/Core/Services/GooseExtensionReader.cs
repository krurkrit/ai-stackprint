// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;

namespace AiStackprint.Services;

/// <summary>
/// Goose extensions in config.yaml: an "extensions:" map of name → enabled, type, name, display_name, description, bundled.
/// Only that block's simple key: value lines are read. Extensions that start a program or reach a server are MCP servers.
/// </summary>
internal sealed class GooseExtensionReader : IPluginReader
{
    private static readonly string[] _mcp = ["stdio", "sse", "streamable_http", "streamablehttp"];

    public string Format => "goose";

    public void Read(string path, PluginContext ctx, List<Item> rows)
    {
        if (!File.Exists(path))
        {
            return;
        }

        try
        {
            var inside = false;
            Dictionary<string, string>? ext = null;
            string? key = null;
            void Flush()
            {
                if (key == null || ext == null)
                {
                    return;
                }

                rows.Add(new Item("Plugin", ext.GetValueOrDefault("display_name") ?? ext.GetValueOrDefault("name") ?? key, MarkdownLite.Plain(ext.GetValueOrDefault("description") ?? ""), ctx.App.Name, ctx.Level, path)
                {
                    App = ctx.App.Id,
                    LevelLabel = ctx.Source?.Label,
                    Scope = ext.GetValueOrDefault("enabled") == "false" ? "disabled" : null,
                    Bundled = ext.GetValueOrDefault("bundled") == "true",
                    Provides = _mcp.Contains(ext.GetValueOrDefault("type")) ? ["mcp"] : []
                });
            }

            foreach (var line in File.ReadLines(path))
            {
                if (line.Length > 0 && !char.IsWhiteSpace(line[0]))
                {
                    Flush();
                    key = null;
                    inside = line.TrimEnd() == "extensions:";
                    continue;
                }

                var indent = line.Length - line.TrimStart().Length;
                var t = line.Trim();
                if (!inside || t.Length == 0 || t.StartsWith('#'))
                {
                    continue;
                }

                var colon = t.IndexOf(':');
                if (colon <= 0)
                {
                    continue;
                }

                if (indent == 2)
                {
                    Flush();
                    key = t[..colon];
                    ext = new Dictionary<string, string>(StringComparer.Ordinal);
                }
                else if (indent == 4 && ext != null)
                {
                    ext.TryAdd(t[..colon], t[(colon + 1)..].Trim().Trim('\'', '"'));
                }
            }

            Flush();
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
    }
}
