// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;

namespace AiStackprint.Services;

/// <summary>The providers an app uses, for the Provider column and filter on Apps, and how that is known. No model name found: none, never a guess.</summary>
/// <param name="Ids">Provider ids, most tokens first; empty when not known.</param>
/// <param name="From">"sessions, 30 days", "config", "sessions and config", "the app itself", or why nothing is known.</param>
public sealed record AppProviders(IReadOnlyList<string> Ids, string From)
{
    /// <summary>Per app id; an account's logs and config files count for its app.</summary>
    public static Dictionary<string, AppProviders> Of(IEnumerable<AppDefinition> defs, IEnumerable<AppUsage> usage, IEnumerable<Item> items, RouteScan routes, ModelTable? table, string home)
    {
        var used = usage.ToLookup(u => u.App.Id);
        var configs = items.Where(i => i.Kind == "Config").ToLookup(i => i.App);
        return defs.GroupBy(d => d.AccountOf ?? d.Id)
            .ToDictionary(g => g.Key, g => One([.. g.Select(d => Providers.Build([d], used[d.Id], configs[d.Id], _ => [], routes, table, home))], g.First()));
    }

    private static AppProviders One(List<ProviderMap> maps, AppDefinition app)
    {
        var groups = maps.SelectMany(m => m.Groups).GroupBy(g => g.Id).OrderByDescending(g => g.Sum(p => p.Tokens)).ToList();
        if (groups.Count == 0)
        {
            return app.RunsModels ? new([Providers.Local], "the app itself") : new([], maps.Exists(m => m.NotMatched.Count > 0) ? "model names not matched" : "no model names in its files");
        }

        var where = groups.SelectMany(g => g).SelectMany(g => g.Models).SelectMany(m => m.Where).ToHashSet();
        var logs = where.Remove(Providers.Logs);
        return new([.. groups.Select(g => g.Key)], logs ? where.Count > 0 ? "sessions and config" : "sessions, 30 days" : "config");
    }
}
