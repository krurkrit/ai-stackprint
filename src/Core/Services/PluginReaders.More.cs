// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Text.RegularExpressions;

using AiStackprint.Models;

namespace AiStackprint.Services;

/// <summary>
/// Codex: ~/.codex/config.toml lists plugins as [plugins."name@marketplace"] with enabled = true | false; each is kept in
/// ~/.codex/plugins/cache/marketplace/name/version/ with a .codex-plugin/plugin.json. The newest version folder is read.
/// </summary>
internal sealed partial class CodexPluginReader : IPluginReader
{
    private static readonly string[] _manifests = [".codex-plugin/plugin.json", ".claude-plugin/plugin.json"];

    public string Format => "codex";

    public void Read(string path, PluginContext ctx, List<Item> rows)
    {
        if (!File.Exists(path))
        {
            return;
        }

        var cache = Path.Combine(Path.GetDirectoryName(path)!, "plugins", "cache");
        try
        {
            string? id = null;
            var enabled = true;
            void Flush()
            {
                if (id == null)
                {
                    return;
                }

                var at = id.IndexOf('@');
                var (name, market) = at > 0 ? (id[..at], id[(at + 1)..]) : (id, "");
                var dir = Newest(Path.Combine(cache, market, name));
                var bundled = market.StartsWith("openai-", StringComparison.Ordinal);   // ships with Codex
                if (dir != null)
                {
                    PluginManifests.Add(rows, ctx, dir, id, _manifests, enabled ? null : "disabled", bundled, Path.GetFileName(dir));
                }
                else
                {
                    rows.Add(new Item("Plugin", id, "", ctx.App.Name, ctx.Level, path)
                    {
                        App = ctx.App.Id,
                        Scope = enabled ? null : "disabled",
                        Bundled = bundled
                    });
                }
            }

            foreach (var line in File.ReadLines(path))
            {
                var t = line.Trim();
                if (t.StartsWith('['))
                {
                    Flush();
                    id = Section().Match(t) is { Success: true } m ? m.Groups[1].Value : null;
                    enabled = true;
                }
                else if (id != null && Enabled().Match(t) is { Success: true } e)
                {
                    enabled = e.Groups[1].Value == "true";
                }
            }

            Flush();
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
    }

    /// <summary>The highest version folder that holds a manifest (folders that are not versions count by date).</summary>
    private static string? Newest(string folder)
    {
        if (!Directory.Exists(folder))
        {
            return null;
        }

        return Directory.EnumerateDirectories(folder).Where(d => PluginManifests.Find(d, _manifests) != null)
            .OrderByDescending(d => Version.TryParse(Path.GetFileName(d), out var v) ? v : new Version())
            .ThenByDescending(Directory.GetLastWriteTimeUtc).FirstOrDefault();
    }

    [GeneratedRegex("""^\[plugins\."([^"]+)"\]$""")]
    private static partial Regex Section();

    [GeneratedRegex(@"^enabled\s*=\s*(true|false)\b")]
    private static partial Regex Enabled();
}
