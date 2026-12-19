// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;

namespace AiStackprint.Services;

/// <summary>
/// Your own tags on skills, plugins, servers and projects (<see cref="TagSet"/>): keys that find the same thing again after a rescan, and adding,
/// removing, renaming and deleting tags. A tag is compared ignoring case and kept as first written. Nothing in the items' own files changes.
/// </summary>
public static partial class Tags
{
    public const string NoTag = "No tag";
    public const int MaxLength = 40;

    /// <summary>
    /// A skill or plugin: the fields <c>ItemBrowser.Same</c> compares, except that a plugin, and a skill inside one, is named by the plugin, not by its folder:
    /// that folder holds the version (<c>cache/market/name/2.5.1</c>), so an update would drop the tags.
    /// </summary>
    public static string Key(Item i) => i.Kind == "Plugin" ? $"item|Plugin|{i.App}|{i.Level}|{i.Name}||{i.Project}"
        : i.Plugin != null ? $"item|{i.Kind}|{i.App}|{i.Level}|{i.Name}|plugin:{i.Plugin}|{i.Project}"
        : $"item|{i.Kind}|{i.App}|{i.Level}|{i.Name}|{i.Path}|{i.Project}";

    /// <summary>A server; one a plugin adds is named by the plugin, not by its file in the plugin's versioned folder.</summary>
    public static string Key(McpServer s) => $"server|{s.Kind}|{s.Name}|{s.Level}|{(s.Plugin != null ? "plugin:" + s.Plugin : s.File)}|{s.Project}";

    public static string ProjectKey(string folder) => "project|" + folder;

    /// <summary>What a key names, for Settings › Tags: skill, plugin, server or project.</summary>
    public static string KindOf(string key) => key.Split('|') switch
    {
        ["item", "Skill", ..] => "skill",
        ["item", "Plugin", ..] => "plugin",
        ["item", var kind, ..] => kind.ToLowerInvariant(),
        ["server", ..] => "server",
        ["project", ..] => "project",
        _ => "item"
    };

    public static IReadOnlyList<string> Of(TagSet set, string key) => set.Items.TryGetValue(key, out var tags) ? tags : [];

    /// <summary>A typed tag as kept: spaces trimmed and collapsed, at most <see cref="MaxLength"/> characters; null when empty or the reserved "No tag".</summary>
    public static string? Clean(string? raw)
    {
        var t = string.Join(' ', (raw ?? "").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        if (t.Length > MaxLength)
        {
            t = t[..MaxLength].TrimEnd();
        }

        return t.Length == 0 || t.Equals(NoTag, StringComparison.OrdinalIgnoreCase) ? null : t;
    }

    /// <summary>Puts a tag on or takes it off; an existing tag of another case keeps its spelling. True when something changed.</summary>
    public static bool Set(TagSet set, string key, string tag, bool on)
    {
        if (Clean(tag) is not { } t)
        {
            return false;
        }

        var list = set.Items.TryGetValue(key, out var have) ? have : [];
        var at = list.FindIndex(x => x.Equals(t, StringComparison.OrdinalIgnoreCase));
        if (on == (at >= 0))
        {
            return false;
        }

        if (on)
        {
            list.Add(Spelling(set, t));
            set.Items[key] = list;
        }
        else
        {
            list.RemoveAt(at);
            if (list.Count == 0)
            {
                set.Items.Remove(key);
            }
        }

        return true;
    }

    /// <summary>Every tag with how many things carry it, A to Z.</summary>
    public static List<(string Tag, int Count)> All(TagSet set) =>
        [.. set.Items.Values.SelectMany(v => v).GroupBy(t => t, StringComparer.OrdinalIgnoreCase)
            .Select(g => (g.First(), g.Count())).OrderBy(g => g.Item1, StringComparer.CurrentCultureIgnoreCase)];

    /// <summary>What carries a tag, by kind ("9 skills, 2 plugins, 1 project").</summary>
    public static string UsedOn(TagSet set, string tag)
    {
        var kinds = set.Items.Where(kv => kv.Value.Contains(tag, StringComparer.OrdinalIgnoreCase)).GroupBy(kv => KindOf(kv.Key))
            .OrderBy(g => Array.IndexOf<string>(["skill", "plugin", "server", "project"], g.Key) is var i and >= 0 ? i : 9)
            .Select(g => g.Count() == 1 ? $"1 {g.Key}" : $"{g.Count()} {g.Key}s");
        return string.Join(", ", kinds);
    }

    /// <summary>Renames a tag everywhere; where a thing already has the new name, the two become one. True when something changed.</summary>
    public static bool Rename(TagSet set, string from, string to)
    {
        if (Clean(to) is not { } t)
        {
            return false;
        }

        var changed = false;
        foreach (var list in set.Items.Values)
        {
            var at = list.FindIndex(x => x.Equals(from, StringComparison.OrdinalIgnoreCase));
            if (at < 0)
            {
                continue;
            }

            list.RemoveAt(at);
            if (!list.Contains(t, StringComparer.OrdinalIgnoreCase))
            {
                list.Insert(at, t);
            }

            changed = true;
        }

        if (changed)
        {
            foreach (var list in set.Items.Values)   // one spelling: a case-only rename changes the merged ones too
            {
                for (var i = 0; i < list.Count; i++)
                {
                    if (list[i].Equals(t, StringComparison.OrdinalIgnoreCase))
                    {
                        list[i] = t;
                    }
                }
            }
        }

        return changed;
    }

    /// <summary>Takes a tag off everything. True when something changed.</summary>
    public static bool Delete(TagSet set, string tag)
    {
        var changed = false;
        foreach (var key in set.Items.Keys.ToList())
        {
            changed |= Set(set, key, tag, false);
        }

        return changed;
    }

    /// <summary>A key's tags, or <see cref="NoTag"/>, for a Tag filter menu.</summary>
    public static IEnumerable<string> FilterValues(TagSet set, string key) => Of(set, key) is { Count: > 0 } tags ? tags : [NoTag];

    /// <summary>The Tag filter's order: tags A to Z, then No tag.</summary>
    public static IEnumerable<string> FilterOrder(IEnumerable<string> values) =>
        values.Where(v => v != NoTag).OrderBy(v => v, StringComparer.CurrentCultureIgnoreCase).Concat(values.Contains(NoTag) ? [NoTag] : []);

    private static string Spelling(TagSet set, string t) =>
        set.Items.Values.SelectMany(v => v).FirstOrDefault(x => x.Equals(t, StringComparison.OrdinalIgnoreCase)) ?? t;
}
