// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Text.RegularExpressions;

using AiStackprint.Models;

namespace AiStackprint.Services;

/// <summary>
/// Gives the uses the logs name (<see cref="ItemUses"/>, by app or account) to what is on this computer. A name that fits nothing listed (removed since,
/// another project's, or one of the app's own) is left out.
/// </summary>
public static partial class UseMatch
{
    [GeneratedRegex("[^a-zA-Z0-9_-]")]
    private static partial Regex NotInToolName();

    /// <summary>What to look for of one kind of thing.</summary>
    /// <param name="Kinds">The uses that can be of it; the first is the kind its app must log.</param>
    /// <param name="Called">What a log may call it.</param>
    /// <param name="NameOf">The name a use gives.</param>
    /// <param name="ProjectFirst">A project's own comes before yours of the same name; else yours does.</param>
    private sealed record Rule<T>(string[] Kinds, Func<T, IReadOnlyList<string>> Apps, Func<T, string?> Project, Func<T, IEnumerable<string>> Called, Func<ItemUse, string> NameOf, bool ProjectFirst);

    /// <summary>
    /// The use of each skill, command or agent (<paramref name="items"/>, one kind). A plugin's is <c>plugin:name</c> in a log. Your own skill or command comes before a
    /// project's of the same name, a project's agent before yours; a project's counts only for sessions in it.
    /// </summary>
    public static Dictionary<Item, UseHistory> Items(IReadOnlyList<Item> items, IReadOnlyDictionary<string, ItemUses> byApp)
    {
        var agents = items.Count > 0 && items[0].Kind == "Agent";
        var command = items.Count > 0 && items[0].Kind == "Command";
        string[] kinds = agents ? [ItemUse.Agent] : command ? [ItemUse.Command, ItemUse.Skill] : [ItemUse.Skill, ItemUse.Command];   // the agent starts a command with its Skill tool; you start a skill with /name
        return Of(items, byApp, new(kinds, i => [i.App], i => i.Project, Names, u => u.Name, agents));
    }

    /// <summary>The calls of each server's tools. A plugin's server is <c>plugin_plugin_server</c> in a log. A language server leaves no trace: not known.</summary>
    public static Dictionary<McpServer, UseHistory> Servers(IReadOnlyList<McpServer> servers, IReadOnlyDictionary<string, ItemUses> byApp)
    {
        var res = Of([.. servers.Where(s => s.Kind == "MCP")], byApp, new(
            [ItemUse.Server], s => s.Apps, s => s.Project,
            s => [NotInToolName().Replace(s.Plugin is { } p ? $"plugin_{p.Split('@')[0]}_{s.Name}" : s.Name, "_")], u => u.Name.Split('/')[0], true));
        foreach (var s in servers.Where(s => s.Kind != "MCP"))
        {
            res[s] = UseHistory.Unknown;
        }

        return res;
    }

    /// <summary>A plugin's uses are those of its skills, commands, agents and servers; one that has none of them (hooks or a language server only) is not known.</summary>
    /// <param name="parts">The uses of every skill, command and agent.</param>
    public static Dictionary<Item, UseHistory> Plugins(IEnumerable<Item> plugins, IReadOnlyDictionary<Item, UseHistory> parts, IReadOnlyDictionary<McpServer, UseHistory> servers)
    {
        var res = new Dictionary<Item, UseHistory>(ReferenceEqualityComparer.Instance);
        var items = parts.Where(p => p.Key.Plugin != null).ToLookup(p => (p.Key.App, p.Key.Plugin!, p.Key.Project), p => p.Value);
        var tools = servers.Where(s => s.Key.Plugin != null).SelectMany(s => s.Key.Apps.Select(a => (App: a, s.Key, s.Value))).ToLookup(s => (s.App, s.Key.Plugin!, s.Key.Project), s => s.Value);
        foreach (var p in plugins)
        {
            var key = (p.App, p.Name, p.Project);
            var known = items[key].Concat(tools[key]).Where(u => u.Known).ToList();
            // a use can be of two of them (a skill and a command of one name): once
            res[p] = known.Count == 0 ? UseHistory.Unknown : new(known.Max(u => u.From), [.. known.SelectMany(u => u.Uses).Distinct(ReferenceEqualityComparer.Instance).Cast<ItemUse>()], known.Exists(u => u.Estimate));
        }

        return res;
    }

    private static Dictionary<T, UseHistory> Of<T>(IReadOnlyList<T> things, IReadOnlyDictionary<string, ItemUses> byApp, Rule<T> rule) where T : class
    {
        var uses = things.ToDictionary(t => t, _ => new List<ItemUse>(), (IEqualityComparer<T>)ReferenceEqualityComparer.Instance);
        foreach (var app in things.SelectMany(rule.Apps).Distinct())
        {
            var named = things.Where(t => rule.Apps(t).Contains(app)).SelectMany(t => rule.Called(t).Select(n => (Name: n, Thing: t))).ToLookup(p => p.Name, p => p.Thing, StringComparer.OrdinalIgnoreCase);
            foreach (var (id, logs) in byApp.Where(a => LimitAccounts.AppOf(a.Key) == LimitAccounts.AppOf(app)))
            {
                foreach (var u in logs.Uses.Where(u => rule.Kinds.Contains(u.Kind)))
                {
                    foreach (var t in Started(named[rule.NameOf(u)], u.Project, rule).Where(t => id == app || rule.Project(t) != null))   // another account's sessions use a project's too, not this account's own
                    {
                        uses[t].Add(u);
                    }
                }
            }
        }

        var res = new Dictionary<T, UseHistory>(ReferenceEqualityComparer.Instance);
        foreach (var (t, list) in uses)
        {
            var read = rule.Apps(t).Select(a => byApp.GetValueOrDefault(a) is { From: not null } r && r.Kinds.Contains(rule.Kinds[0]) ? r : null).ToList();
            var known = read.OfType<ItemUses>().ToList();
            res[t] = known.Count == 0 || (known.Count < read.Count && list.Count == 0)   // an app that does not log it may have used it
                ? UseHistory.Unknown : new(known.Max(r => r.From), list, known.Exists(r => r.Estimate));
        }

        return res;
    }

    /// <summary>What a log may call it: a skill by its folder (what the apps go by) or its name; with the plugin before it for a plugin's.</summary>
    private static HashSet<string> Names(Item i)
    {
        var prefix = i.Plugin is { } p ? p.Split('@')[0] + ":" : "";
        return new(i.Kind == "Skill" ? [prefix + i.Name, prefix + Path.GetFileName(Path.GetDirectoryName(i.Path) ?? "")] : [prefix + i.Name], StringComparer.OrdinalIgnoreCase);
    }

    private static List<T> Started<T>(IEnumerable<T> named, string project, Rule<T> rule)
    {
        var here = named.Where(t => InProject(rule.Project(t), project)).ToList();
        var first = here.Where(t => rule.Project(t) != null == rule.ProjectFirst).ToList();
        return first.Count > 0 ? first : here;   // the same name twice at one level: both, so neither is called unused by mistake
    }

    /// <summary>It works in a session of <paramref name="session"/> (a project's name): it is of no project, or of that one.</summary>
    private static bool InProject(string? project, string session) => project == null || LogParsers.ProjectName(project).Equals(session, StringComparison.OrdinalIgnoreCase);
}
