// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Text.Json;
using System.Text.Json.Nodes;

using AiStackprint.Models;

namespace AiStackprint.Services;

/// <summary>
/// One file with your settings, custom apps, project folders, model changes and the usage archive (<c>ai-stackprint-export.json</c>): only your changes, or every value.
/// Never state, caches, logs or anything from the apps' own files; paths under your home folder are written as <c>~/…</c>.
/// </summary>
public static class DataExport
{
    public static readonly string FileName = "ai-stackprint-export.json";

    /// <summary>The export format's version; an import refuses a newer one.</summary>
    internal const int Version = 1;

    /// <param name="allValues">Every value (settings with their defaults, models with the model data) instead of only your changes.</param>
    /// <param name="modelSource">The model data before your changes; null: the data in use.</param>
    public static JsonObject Build(DataParts parts, bool allValues, DataFiles f, DateOnly today, JsonObject? modelSource)
    {
        var o = new JsonObject
        {
            ["version"] = Version,
            ["exported"] = today.ToString("yyyy-MM-dd"),
            ["values"] = allValues ? "all" : "changes"
        };
        if (parts.HasFlag(DataParts.Settings))
        {
            var mine = MySettings(f.Settings);
            o["settings"] = allValues ? JsonLayers.Merge(SettingsStore.DefaultJson(), mine) : mine;
        }

        if (parts.HasFlag(DataParts.Apps))
        {
            o["apps"] = JsonSerializer.SerializeToNode(AppCatalog.Read(f.Apps).Defs.Where(d => d.Origin == AppOrigin.Custom).ToList(), AppCatalog._opt);
        }

        if (parts.HasFlag(DataParts.Projects))
        {
            o["projects"] = new JsonArray([.. ProjectStore.Load(f.Projects, f.Home).Select(p =>
            {
                var n = new JsonObject
                {
                    ["path"] = ProjectStore.ToFile(p.Path, f.Home),
                    ["added"] = p.Added.ToUniversalTime().ToString("O"),
                };
                if (p.Apps != null)
                {
                    n["apps"] = ProjectStore.AppsNode(p.Apps);
                }

                return (JsonNode)n;
            })]);
            if (f.Tags != null && TagStore.Load(f.Tags) is { Items.Count: > 0 } tags)
            {
                o["tags"] = Tags.ToExport(tags, f.Home);
            }
        }

        if (parts.HasFlag(DataParts.Models))
        {
            var mine = ModelCatalog.ReadOverrides(f.Models) ?? [];
            if (allValues)
            {
                var all = (JsonObject)(modelSource ?? ModelCatalog.SourceModels()).DeepClone();
                foreach (var (k, v) in mine)
                {
                    all[k] = all[k] is JsonObject theirs && v is JsonObject yours ? JsonLayers.Merge(theirs, yours) : v?.DeepClone();
                }
                mine = all;
            }
            o["models"] = mine.DeepClone();
        }

        if (parts.HasFlag(DataParts.Usage) && f.Usage != null && new UsageArchive(f.Usage).ToJson() is { } usage)
        {
            o["usage"] = usage;   // counts of past days: no prompts, file names or paths
        }

        return o;
    }

    public static JsonObject Build(DataParts parts, bool allValues, DataFiles f, DateOnly today) => Build(parts, allValues, f, today, null);

    /// <summary>Writes the export (indented) through a temp file.</summary>
    public static void Write(string path, JsonObject export)
    {
        var tmp = path + ".tmp";
        File.WriteAllText(tmp, export.ToJsonString(new JsonSerializerOptions { WriteIndented = true }) + "\n");
        File.Move(tmp, path, true);
    }

    /// <summary>Your settings that differ from the defaults (what settings.json holds).</summary>
    internal static JsonObject MySettings(string file)
    {
        return SettingsStore.Changes(SettingsStore.Load(file));
    }
}
