// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Text.Json.Nodes;

using AiStackprint.Models;

namespace AiStackprint.Services;

/// <summary>Tags in an export: paths in the keys under the home folder are written from <c>~</c>, so they fit another user name or computer.</summary>
public static partial class Tags
{
    public static JsonObject ToExport(TagSet set, string home)
    {
        var o = new JsonObject();
        foreach (var (key, tags) in set.Items.OrderBy(kv => kv.Key, StringComparer.Ordinal))
        {
            o[MapKey(key, s => ProjectStore.ToFile(s, home))] = new JsonArray([.. tags.Select(t => (JsonNode)t)]);
        }

        return o;
    }

    /// <summary>Adds the tags of an export to <paramref name="into"/> (a preview passes a <see cref="Copy"/>). The count of tags added.</summary>
    public static int Merge(JsonObject data, string home, TagSet into)
    {
        var added = 0;
        foreach (var (key, node) in data)
        {
            if (node is not JsonArray list)
            {
                continue;
            }

            var local = MapKey(key, s => ProjectStore.FromFile(s, home));
            foreach (var tag in list.OfType<JsonValue>().Select(v => v.TryGetValue<string>(out var t) ? t : null).OfType<string>())
            {
                if (Set(into, local, tag, true))
                {
                    added++;
                }
            }
        }

        return added;
    }

    public static TagSet Copy(TagSet set) => new() { Items = set.Items.ToDictionary(kv => kv.Key, kv => kv.Value.ToList(), StringComparer.Ordinal) };

    /// <summary>Maps each path part of a key (a part that starts with the home folder, or with ~).</summary>
    private static string MapKey(string key, Func<string, string> path) =>
        string.Join('|', key.Split('|').Select((part, i) => i > 0 && (part.StartsWith('~') || Path.IsPathRooted(part)) ? path(part) : part));
}
