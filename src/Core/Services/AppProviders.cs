// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;

namespace AiStackprint.Services;

/// <summary>The providers an app uses, for the Provider column and filter on Apps, and how that is known. No model name found: none, never a guess.</summary>
/// <param name="Ids">Provider ids, most tokens first; empty when not known.</param>
/// <param name="From">How the providers are known: from its sessions, its config or both, or why nothing is known.</param>
public sealed record AppProviders(IReadOnlyList<string> Ids, Phrase From)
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
            return app.RunsModels ? new([Providers.Local], Phrase.Of("apps.provider.itself")) : new([], maps.Exists(m => m.NotMatched.Count > 0) ? Phrase.Of("apps.provider.notMatched") : Phrase.Of("apps.provider.noNames"));
        }

        var where = groups.SelectMany(g => g).SelectMany(g => g.Models).SelectMany(m => m.Where).ToHashSet();
        var logs = where.Remove(Providers.Logs);
        return new([.. groups.Select(g => g.Key)], logs ? where.Count > 0 ? Phrase.Of("apps.provider.both") : Phrase.Of("apps.provider.sessions") : Phrase.Of("apps.provider.config"));
    }
}
