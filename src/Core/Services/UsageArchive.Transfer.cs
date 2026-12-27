// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Text.Json;
using System.Text.Json.Nodes;

namespace AiStackprint.Services;

public sealed partial class UsageArchive
{
    /// <summary>
    /// The archive for an export: <c>{ "app id": { "buckets": […], "hours": […], "spans": […], "uses": […] } }</c>, or null when it holds nothing.
    /// Counts only, as in the files: a session has no log path.
    /// </summary>
    public JsonObject? ToJson()
    {
        var o = new JsonObject();
        foreach (var id in AppIds())
        {
            var d = Read(id, DateOnly.MinValue, DateOnly.MaxValue);
            o[id] = new JsonObject
            {
                ["buckets"] = JsonSerializer.SerializeToNode(d.Buckets, _json),
                ["hours"] = JsonSerializer.SerializeToNode(d.Hours, _json),
                ["spans"] = JsonSerializer.SerializeToNode(d.Spans, _json),
                ["uses"] = JsonSerializer.SerializeToNode(d.Uses, _json)
            };
        }

        return o.Count == 0 ? null : o;
    }

    /// <summary>The apps of an exported archive (<see cref="ToJson"/>) as reads <see cref="Save"/> takes. Throws <see cref="JsonException"/> when it cannot be read.</summary>
    public static Dictionary<string, UsageResult> FromJson(JsonObject o)
    {
        var apps = new Dictionary<string, UsageResult>();
        foreach (var (id, node) in o)
        {
            if (node is not JsonObject app)
            {
                continue;
            }

            var buckets = app["buckets"].Deserialize<List<UsageBucket>>(_json) ?? [];
            var hours = app["hours"].Deserialize<List<HourUse>>(_json) ?? [];
            var spans = app["spans"].Deserialize<List<SessionUse>>(_json) ?? [];
            apps[id] = new UsageResult(buckets, 0, 0, false, null, hours, spans, Uses: app["uses"].Deserialize<List<ItemUse>>(_json));
        }

        return apps;
    }
}
