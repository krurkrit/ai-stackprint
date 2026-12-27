// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Text.Json;
using System.Text.Json.Nodes;

using AiStackprint.Models;

namespace AiStackprint.Services;

/// <summary>
/// Imports an export (<see cref="DataExport"/>): a preview of every change first, then a backup of each file it writes to <c>backups/import-…</c>, then a merge:
/// imported values go over yours, and only values that differ from the defaults or the model data are saved. Consents to network calls are never imported.
/// </summary>
public static partial class DataImport
{
    /// <summary>A group of settings (fonts, colors) is the same when merging the imported part into it changes nothing; anything else when equal.</summary>
    private static bool Same(JsonNode? mine, JsonNode? theirs) =>
        mine is JsonObject m && theirs is JsonObject t ? JsonNode.DeepEquals(JsonLayers.Merge(m, t), m) : JsonNode.DeepEquals(mine, theirs);

    /// <summary>What <see cref="ImportChange.What"/> says for the tags (they travel with the projects).</summary>
    public const string TagsRow = "Tags";

    /// <summary>Settings that turn on network calls: always left as they are here.</summary>
    public static readonly string[] Consents = ["limitsEnabled", "checkUpdates", "autoUpdate", "checkItemUpdates", "updateHosts", "benchmarksEnabled", "checkStatus", "loadWebImages", "limitAccounts", "checkLanguages"];

    public static ImportPlan Plan(string json, DataFiles f, JsonObject? modelSource)
    {
        JsonObject data;
        try
        {
            data = JsonNode.Parse(json, documentOptions: new()
            {
                CommentHandling = JsonCommentHandling.Skip,
                AllowTrailingCommas = true
            }) as JsonObject
                ?? throw new ImportRefusedException(Phrase.Of("transfer.not.export"));
        }
        catch (JsonException e) { throw new ImportRefusedException(Phrase.Of("transfer.not.json", ("line", (e.LineNumber ?? 0) + 1))); }

        if (data["version"] is not JsonValue v || !v.TryGetValue(out int version) || data["exported"] == null)
        {
            throw new ImportRefusedException(Phrase.Of("transfer.not.export"));
        }

        if (version > DataExport.Version)
        {
            throw new ImportRefusedException(Phrase.Of("transfer.not.newer"));
        }

        if (data["settings"] is JsonObject imported)
        {
            FontRoleMigration.Apply(imported);   // an export from before the font roles were renamed
        }

        var changes = new List<ImportChange>();
        var notes = new List<Phrase>();
        var missing = new List<string>();
        if (data["settings"] is JsonObject settings)
        {
            var current = JsonLayers.Merge(SettingsStore.DefaultJson(), DataExport.MySettings(f.Settings));
            foreach (var (k, value) in settings)
            {
                if (Consents.Contains(k))
                {
                    notes.Add(Phrase.Of("transfer.note.consent", ("setting", ImportLabels.Setting(k))));
                }
                else if (!Same(current[k], value))
                {
                    changes.Add(new(DataParts.Settings, k, Said(Show(current[k])), Said(Show(value))));
                }
            }
        }

        if (data["models"] is JsonObject models)
        {
            var source = modelSource ?? ModelCatalog.SourceModels();
            var mine = ModelCatalog.ReadOverrides(f.Models) ?? [];
            foreach (var (key, node) in models)
            {
                if (node is not JsonObject theirs)
                {
                    continue;
                }

                var now = Leaves(Used(source[key] as JsonObject, mine[key] as JsonObject));
                foreach (var (path, after) in Leaves(theirs))
                {
                    if (now.GetValueOrDefault(path) != after)
                    {
                        changes.Add(new(DataParts.Models, $"{key} · {path}", Said(now.GetValueOrDefault(path)), Said(after)));
                    }
                }
            }
        }

        if (data["apps"] is JsonArray apps)
        {
            var have = AppCatalog.Read(f.Apps);
            foreach (var def in Apps(apps))
            {
                if (AppCatalog.Refuse(def) != null)
                {
                    notes.Add(Phrase.Of("transfer.note.builtIn", ("app", def.Name)));
                }
                else if (have.Defs.Find(d => d.Id == def.Id) is not { } old || JsonSerializer.Serialize(old, AppCatalog._opt) != JsonSerializer.Serialize(def, AppCatalog._opt))
                {
                    changes.Add(new(DataParts.Apps, def.Name, have.Defs.Exists(d => d.Id == def.Id) ? Phrase.Of("transfer.yours") : null, Phrase.Of("transfer.theirs")));
                }
            }
        }

        if (data["projects"] is JsonArray projects)
        {
            var have = ProjectStore.Load(f.Projects, f.Home);
            foreach (var p in Projects(projects, f.Home).Where(p => !have.Exists(h => ProjectStore.Same(h.Path, p.Path))))
            {
                if (Directory.Exists(p.Path))
                {
                    changes.Add(new(DataParts.Projects, p.Path, null, Phrase.Of("transfer.added")));
                }
                else
                {
                    missing.Add(p.Path);
                }
            }
        }

        if (f.Tags != null && data["tags"] is JsonObject tags && Tags.Merge(tags, f.Home, Tags.Copy(TagStore.Load(f.Tags))) is var n and > 0)
        {
            changes.Add(new(DataParts.Projects, TagsRow, null, Phrase.Of("transfer.tagsAdded", ("count", n))));
        }

        if (data["usage"] is JsonObject usage && f.Usage != null)
        {
            var have = new UsageArchive(f.Usage);
            foreach (var (id, read) in Usage(usage))
            {
                if (have.WouldChange(id, read) is { Count: > 0 } days)
                {
                    var kept = have.Span(id);
                    changes.Add(new(DataParts.Usage, id, kept == null ? null : Phrase.Of("common.days", ("count", have.Read(id, DateOnly.MinValue, DateOnly.MaxValue).Buckets.Select(b => b.Day).Distinct().Count())),
                        Phrase.Of("transfer.daysAdded", ("count", days.Count), ("from", Day(days[0])), ("to", Day(days[^1])))));
                }
            }
        }

        var all = data["values"] is JsonValue s && s.TryGetValue(out string? mode) && mode == "all";
        return new(data, all, changes, missing, notes);
    }

    public static ImportPlan Plan(string json, DataFiles f) => Plan(json, f, null);

    private static JsonObject Used(JsonObject? theirs, JsonObject? yours) =>
        theirs != null && yours != null ? JsonLayers.Merge(theirs, yours) : (JsonObject?)(yours ?? theirs)?.DeepClone() ?? [];

    /// <summary>A model's values by path ("price.input" → "4"), for the preview.</summary>
    internal static Dictionary<string, string> Leaves(JsonObject o, string prefix = "")
    {
        var d = new Dictionary<string, string>();
        foreach (var (k, v) in o)
        {
            if (v is JsonObject inner)
            {
                foreach (var (p, x) in Leaves(inner, prefix + k + "."))
                {
                    d[p] = x;
                }
            }
            else if (v != null)
            {
                d[prefix + k] = Show(v)!;
            }
        }
        return d;
    }

    private static Phrase? Said(string? value) => value == null ? null : Phrase.Raw(value);

    private static Phrase Day(DateOnly d) => Phrase.Date(d.ToDateTime(TimeOnly.MinValue), "date.dayMonthYear");

    private static string? Show(JsonNode? n) => n switch
    {
        null => null,
        JsonValue v when v.TryGetValue(out string? s) => s,
        _ => n.ToJsonString(),
    };

    private static Dictionary<string, UsageResult> Usage(JsonObject usage)
    {
        try { return UsageArchive.FromJson(usage); }
        catch (JsonException) { throw new ImportRefusedException(Phrase.Of("transfer.not.usage")); }
    }

    private static List<AppDefinition> Apps(JsonArray apps)
    {
        try { return apps.Deserialize<List<AppDefinition>>(AppCatalog._opt) ?? []; }
        catch (JsonException) { throw new ImportRefusedException(Phrase.Of("transfer.not.apps")); }
    }

    private static IEnumerable<SavedProject> Projects(JsonArray projects, string home)
    {
        foreach (var p in projects.OfType<JsonObject>())
        {
            if (p["path"] is JsonValue v && v.TryGetValue(out string? path) && path.Length > 0)
            {
                var added = p["added"] is JsonValue a && a.TryGetValue(out string? s) && DateTime.TryParse(s, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.RoundtripKind, out var t) ? t.ToUniversalTime() : DateTime.UtcNow;
                yield return new(ProjectStore.FromFile(path, home), added, ProjectStore.ReadApps(p["apps"]));
            }
        }
    }
}
