// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Text.Json;

using AiStackprint.Models;

namespace AiStackprint.Services;

/// <summary>
/// Claude Code plugins against the marketplace copy on this computer: no network, no host. Installed: <c>installed_plugins.json</c> (version and commit of each plugin, at each scope).
/// Latest, as that copy lists it, in this order: the entry's <c>version</c>; for a plugin inside the marketplace (a relative <c>source</c>) the version of its own manifest;
/// for a plugin in a git repository the commit its entry pins (<c>sha</c>), compared with the installed commit. An entry that pins nothing follows the repository's head, which only
/// the network knows: Cannot check. The copy is only as new as Claude Code's last marketplace refresh; the source line says when that was.
/// </summary>
public sealed class MarketplaceUpdates : IUpdateSource
{
    public string Id => "marketplace";
    public string? Host => null;
    public string UsedFor => "Claude Code plugins, against the marketplace copy on this computer";

    /// <summary>The key of a plugin row in the report: its id, and for a plugin installed at a project or local scope also the scope and project.</summary>
    public static string KeyOf(string pluginId, string? scope, string? project) =>
        scope is null or "user" ? pluginId : $"{pluginId}|{scope}|{project}";

    public Task<IReadOnlyList<UpdateItem>> CheckAsync(UpdateContext context, CancellationToken ct)
    {
        var res = new List<UpdateItem>();
        foreach (var d in context.Defs.Where(d => d.PluginFormat == "claude" && d.PluginManifest is { Length: > 0 }))
        {
            var installed = Path.GetFullPath(Expand(d.PluginManifest!, context.Home));
            if (File.Exists(installed))
            {
                res.AddRange(Check(d, installed));
            }
        }

        return Task.FromResult<IReadOnlyList<UpdateItem>>(res);
    }

    private static List<UpdateItem> Check(AppDefinition d, string installedFile)
    {
        var folder = Path.GetDirectoryName(installedFile)!;
        var markets = KnownMarketplaces(Path.Combine(folder, "known_marketplaces.json"), folder);
        var catalogs = new Dictionary<string, JsonDocument?>(StringComparer.Ordinal);
        var res = new List<UpdateItem>();
        try
        {
            using var doc = JsonDocument.Parse(ContextBudget.ReadText(installedFile), ConfigJson.Jsonc);
            if (!doc.RootElement.TryGetProperty("plugins", out var plugins) || plugins.ValueKind != JsonValueKind.Object)
            {
                return res;
            }

            foreach (var p in plugins.EnumerateObject())
            {
                var (name, market) = Split(p.Name);
                foreach (var e in p.Value.ValueKind == JsonValueKind.Array ? [.. p.Value.EnumerateArray()] : new List<JsonElement> { p.Value })
                {
                    var scope = ConfigJson.Str(e, "scope") ?? "user";
                    var project = ConfigJson.Str(e, "projectPath");
                    var version = ConfigJson.Str(e, "version");
                    var sha = ConfigJson.Str(e, "gitCommitSha");
                    var shown = version ?? Short(sha);
                    var key = KeyOf(p.Name, scope, project);
                    if (market == null || !markets.TryGetValue(market, out var where))
                    {
                        res.Add(new("Plugin", key, p.Name, d.Id, shown, null, UpdateStatus.Unknown, "no marketplace of this name is set up", null));
                        continue;
                    }

                    if (!catalogs.TryGetValue(market, out var catalog))
                    {
                        catalogs[market] = catalog = Catalog(where.Folder);
                    }

                    var source = $"marketplace {market}" + (where.Refreshed is { } r ? $", refreshed {r:yyyy-MM-dd}" : "");
                    res.Add(Latest(catalog, where.Folder, name) is not { } latest ? new("Plugin", key, p.Name, d.Id, shown, null, UpdateStatus.Unknown, "it is no longer in the marketplace", source)
                        : Compare(key, p.Name, d.Id, version, sha, latest, source));
                }
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException)
        {
            throw new IOException("installed_plugins.json: " + e.Message, e);
        }
        finally
        {
            foreach (var c in catalogs.Values)
            {
                c?.Dispose();
            }
        }

        return res;
    }

    private static UpdateItem Compare(string key, string id, string app, string? version, string? sha, (string? Version, string? Sha) latest, string source)
    {
        if (latest.Version != null && version != null)
        {
            return new("Plugin", key, id, app, version, latest.Version, UpdateStatus.Of(version, latest.Version), null, source);
        }

        if (latest.Sha != null && sha != null)
        {
            return new("Plugin", key, id, app, version ?? Short(sha), version == null ? Short(latest.Sha) : latest.Version ?? Short(latest.Sha), UpdateStatus.Of(sha, latest.Sha), null, source);
        }

        return new("Plugin", key, id, app, version ?? Short(sha), null, UpdateStatus.Unknown, "the marketplace pins no version, so it follows the repository's latest (only the network knows it)", source);
    }

    /// <summary>The version and pinned commit a catalog entry lists for a plugin; null when the plugin is not in it.</summary>
    private static (string? Version, string? Sha)? Latest(JsonDocument? catalog, string marketFolder, string name)
    {
        if (catalog == null || !catalog.RootElement.TryGetProperty("plugins", out var list) || list.ValueKind != JsonValueKind.Array)
        {
            return null;
        }

        if (list.EnumerateArray().FirstOrDefault(e => ConfigJson.Str(e, "name") == name) is { ValueKind: JsonValueKind.Object } entry)
        {
            var version = ConfigJson.Str(entry, "version");
            string? sha = null;
            if (entry.TryGetProperty("source", out var src))
            {
                if (src.ValueKind == JsonValueKind.String && version == null)
                {
                    version = ManifestVersion(marketFolder, src.GetString()!);   // a plugin inside the marketplace: its own manifest
                }
                else if (src.ValueKind == JsonValueKind.Object)
                {
                    sha = ConfigJson.Str(src, "sha");
                }
            }

            return (version, sha);
        }

        return null;
    }

    /// <summary>The version in <c>.claude-plugin/plugin.json</c> of a plugin that lives inside the marketplace, at a relative path; null when it has none or the path leaves the marketplace.</summary>
    private static string? ManifestVersion(string marketFolder, string relative)
    {
        var dir = Path.GetFullPath(Path.Combine(marketFolder, relative.Replace('/', Path.DirectorySeparatorChar)));
        if (!ContextBudget.Inside(dir, marketFolder))
        {
            return null;
        }

        var file = Path.Combine(dir, ".claude-plugin", "plugin.json");
        try
        {
            using var doc = JsonDocument.Parse(ContextBudget.ReadText(file), ConfigJson.Jsonc);
            return ConfigJson.Str(doc.RootElement, "version");
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException)
        {
            return null;
        }
    }

    private static JsonDocument? Catalog(string marketFolder)
    {
        try { return JsonDocument.Parse(File.ReadAllText(Path.Combine(marketFolder, ".claude-plugin", "marketplace.json")), ConfigJson.Jsonc); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException) { return null; }
    }

    /// <summary>Each marketplace's folder and when Claude Code last refreshed it, from <c>known_marketplaces.json</c>; a folder that is not listed is looked for under <c>marketplaces/</c>.</summary>
    private static Dictionary<string, (string Folder, DateTime? Refreshed)> KnownMarketplaces(string file, string pluginsFolder)
    {
        var res = new Dictionary<string, (string, DateTime?)>(StringComparer.Ordinal);
        try
        {
            using var doc = JsonDocument.Parse(ContextBudget.ReadText(file), ConfigJson.Jsonc);
            foreach (var m in doc.RootElement.EnumerateObject())
            {
                var folder = ConfigJson.Str(m.Value, "installLocation") ?? Path.Combine(pluginsFolder, "marketplaces", m.Name);
                res[m.Name] = (folder, DateTime.TryParse(ConfigJson.Str(m.Value, "lastUpdated"), System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.AdjustToUniversal | System.Globalization.DateTimeStyles.AssumeUniversal, out var t) ? t : null);
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException or InvalidOperationException) { }

        foreach (var dir in Directory.Exists(Path.Combine(pluginsFolder, "marketplaces")) ? Directory.EnumerateDirectories(Path.Combine(pluginsFolder, "marketplaces")) : [])
        {
            res.TryAdd(Path.GetFileName(dir), (dir, null));
        }

        return res;
    }

    private static (string Name, string? Market) Split(string id)
    {
        var at = id.LastIndexOf('@');
        return at > 0 ? (id[..at], id[(at + 1)..]) : (id, null);
    }

    private static string? Short(string? sha) => sha is { Length: > 7 } ? sha[..7] : sha;

    private static string Expand(string path, string home) => path.StartsWith("~/", StringComparison.Ordinal) ? Path.Combine(home, path[2..].Replace('/', Path.DirectorySeparatorChar)) : PathUtil.Expand(path);
}
