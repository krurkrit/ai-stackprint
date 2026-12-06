// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;

namespace AiStackprint.Services;

/// <summary>
/// What the "Apps" chart draws: apps on the left, kinds (plugins, skills, commands, agents, servers) in the middle, levels on the right;
/// a ribbon per app and kind (<see cref="Ribbons"/>) and one per kind and level (<see cref="Places"/>).
/// </summary>
public sealed record AppToolkit(IReadOnlyList<ToolkitNode> Apps, IReadOnlyList<ToolkitNode> Kinds, IReadOnlyList<ToolkitRibbon> Ribbons,
    IReadOnlyList<ToolkitNode> Levels, IReadOnlyList<ToolkitPlace> Places)
{
    /// <summary>Levels in the order they are drawn (as <c>Levels.Order</c> in the app).</summary>
    public static readonly string[] LevelKeys = ["System", "Local", "Project", "User"];

    /// <summary>Kind keys in the order they are drawn; the first four are <see cref="Item.Kind"/> values, the last one is MCP and LSP servers.</summary>
    public static readonly string[] KindKeys = ["Plugin", "Skill", "Command", "Agent", "Server"];

    private static readonly Dictionary<string, string> _names = new()
    {
        ["Plugin"] = "Plugins",
        ["Skill"] = "Skills",
        ["Command"] = "Commands",
        ["Agent"] = "Agents",
        ["Server"] = "Servers",
    };

    /// <summary>Apps with a node of their own; the rest fold into one "Others" node.</summary>
    public const int MaxApps = 6;

    /// <summary>The kind's name as the chart says it ("Skills").</summary>
    public static string KindName(string key) => _names.GetValueOrDefault(key, key);

    /// <summary>Nothing to draw: the card is not shown.</summary>
    public bool Empty => Ribbons.Count == 0;

    /// <summary>Counts per app and kind. A skill, command or agent inside a plugin counts once, under its own kind (the plugin counts as a plugin).
    /// A server used by several apps adds a ribbon to each, and counts once in its node.</summary>
    public static AppToolkit From(IEnumerable<Item> items, IEnumerable<McpServer> servers, IEnumerable<AppInfo> apps)
    {
        var names = apps.GroupBy(a => a.Id).ToDictionary(g => g.Key, g => g.First().Name);
        var counts = new Dictionary<string, Dictionary<string, int>>();   // app id -> kind -> count
        var places = new Dictionary<(string Kind, string Level), int>();   // kind and level -> count, each item or server once

        void Place(string kind, string level)
        {
            if (LevelKeys.Contains(level))
            {
                places[(kind, level)] = places.GetValueOrDefault((kind, level)) + 1;
            }
        }

        void Add(string app, string kind)
        {
            if (!counts.TryGetValue(app, out var perKind))
            {
                counts[app] = perKind = [];
            }

            perKind[kind] = perKind.GetValueOrDefault(kind) + 1;
        }

        foreach (var item in items.Where(i => i.App != "" && KindKeys.Contains(i.Kind)))
        {
            Add(item.App, item.Kind);
            Place(item.Kind, item.Level);
        }

        var serverCount = 0;
        foreach (var server in servers)
        {
            var named = server.Apps.Where(a => a != "").Distinct().ToList();
            if (named.Count > 0)
            {
                serverCount++;
                Place("Server", server.Level);
            }

            foreach (var app in named)
            {
                Add(app, "Server");
            }
        }

        var ranked = counts
            .Select(c => (Id: c.Key, Name: names.GetValueOrDefault(c.Key, c.Key), Total: c.Value.Values.Sum(), Kinds: c.Value))
            .OrderByDescending(a => a.Total).ThenBy(a => a.Name, StringComparer.OrdinalIgnoreCase).ThenBy(a => a.Id, StringComparer.Ordinal)
            .ToList();
        var shown = ranked.Take(MaxApps).ToList();
        var rest = ranked.Skip(shown.Count).ToList();

        var left = shown.Select(a => new ToolkitNode(a.Id, a.Name, a.Total)).ToList();
        var ribbons = new List<ToolkitRibbon>();
        for (var i = 0; i < shown.Count; i++)
        {
            ribbons.AddRange(KindKeys.Where(shown[i].Kinds.ContainsKey).Select(k => new ToolkitRibbon(i, k, shown[i].Kinds[k])));
        }

        if (rest.Count > 0)
        {
            left.Add(new ToolkitNode(null, "Others", rest.Sum(a => a.Total), rest.Count));
            ribbons.AddRange(KindKeys.Select(k => (Kind: k, Count: rest.Sum(a => a.Kinds.GetValueOrDefault(k)))).Where(k => k.Count > 0)
                .Select(k => new ToolkitRibbon(left.Count - 1, k.Kind, k.Count)));
        }

        var right = KindKeys
            .Select(k => (Key: k, Count: k == "Server" ? serverCount : ribbons.Where(r => r.Kind == k).Sum(r => r.Count)))
            .Where(k => k.Count > 0)
            .Select(k => new ToolkitNode(k.Key, KindName(k.Key), k.Count))
            .ToList();
        var flows = KindKeys.SelectMany(k => LevelKeys.Where(l => places.ContainsKey((k, l))).Select(l => new ToolkitPlace(k, l, places[(k, l)]))).ToList();
        var levels = LevelKeys.Select(l => new ToolkitNode(l, l, flows.Where(f => f.Level == l).Sum(f => f.Count))).Where(l => l.Count > 0).ToList();
        return new AppToolkit(left, right, ribbons, levels, flows);
    }

    /// <summary>Whether a node's ribbons add up to more than its count: a server is used by several apps (the tip says "shared by N apps").</summary>
    public bool Shared(string kind) => Ribbons.Where(r => r.Kind == kind).Sum(r => r.Count) > (Kinds.FirstOrDefault(k => k.Id == kind)?.Count ?? 0);
}
