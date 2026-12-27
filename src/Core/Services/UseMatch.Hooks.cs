// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

public static partial class UseMatch
{
    /// <summary>
    /// The runs of each hook, by its event and command. A run without a command (<see cref="ItemUse.HookName"/>) is of the only hook on its event, else of none in
    /// particular (<see cref="HookUse.Unnamed"/>). Also returns every run on an event that has a hook listed, each once, for the totals.
    /// </summary>
    public static (Dictionary<Hook, HookUse> Hooks, List<ItemUse> All) Hooks(IReadOnlyList<Hook> hooks, IReadOnlyDictionary<string, ItemUses> byApp)
    {
        var own = hooks.ToDictionary(h => h, _ => new List<ItemUse>(), (IEqualityComparer<Hook>)ReferenceEqualityComparer.Instance);
        var unnamed = hooks.ToDictionary(h => h, _ => new List<ItemUse>(), (IEqualityComparer<Hook>)ReferenceEqualityComparer.Instance);
        var all = new List<ItemUse>();
        foreach (var (id, logs) in byApp)
        {
            var on = hooks.Where(h => h.Apps.Contains(id) || (h.Project != null && h.Apps.Any(a => LimitAccounts.AppOf(a) == LimitAccounts.AppOf(id)))).ToLookup(h => h.Event, StringComparer.OrdinalIgnoreCase);
            foreach (var u in logs.Uses.Where(u => u.Kind is ItemUse.Hook or ItemUse.HookFailed))
            {
                var (ev, command) = u.HookParts;
                var here = on[ev].Where(h => InProject(h.Project, u.Project)).ToList();
                var ran = command == "" ? here : here.Where(h => h.What == command).ToList();
                if (ran.Count == 0)
                {
                    continue;
                }

                all.Add(u);
                foreach (var h in ran)
                {
                    (command != "" || ran.Count == 1 ? own : unnamed)[h].Add(u);
                }
            }
        }

        var res = new Dictionary<Hook, HookUse>(ReferenceEqualityComparer.Instance);
        foreach (var h in hooks)
        {
            var known = h.Apps.Select(a => byApp.GetValueOrDefault(a)).OfType<ItemUses>().Where(r => r.From != null && r.Kinds.Contains(ItemUse.Hook)).ToList();
            UseHistory Of(string kind) => new(known.Max(r => r.From), [.. own[h].Where(u => u.Kind == kind)], false);
            res[h] = known.Count == 0 ? HookUse.Unknown : new(Of(ItemUse.Hook), Of(ItemUse.HookFailed), [.. unnamed[h].Where(u => u.Kind == ItemUse.Hook)]);
        }

        return (res, all);
    }
}
