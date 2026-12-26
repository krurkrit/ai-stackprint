// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>The Usage page's Provider filter: what each provider cost, and a usage read with only the chosen providers' models left in.</summary>
public sealed class ProviderUse(ModelTable? table, IReadOnlySet<string> localApps)
{
    /// <summary>The value of a model no provider was found for.</summary>
    public const string NotMatched = "";

    private readonly Dictionary<(string, bool), string> _known = [];

    /// <param name="routes">Where each app sends its requests: an app that asks this computer has Local models (as on Models › Providers).</param>
    public static ProviderUse For(IEnumerable<AppUsage> apps, RouteScan routes, ModelTable? table) =>
        new(table, apps.Where(a => routes.Of(a.App)?.Local == true).Select(a => a.App.Id).ToHashSet());

    public static Phrase Name(string id) => id == NotMatched ? Phrase.Of("provider.notMatched") : Providers.Name(id);

    private string Of(AppUsage app, string model)
    {
        var key = (model, localApps.Contains(app.App.Id));
        if (!_known.TryGetValue(key, out var id))
        {
            id = Providers.Of(model, table, key.Item2) ?? NotMatched;
            _known[key] = id;
        }

        return id;
    }

    /// <summary>Each provider with use, the most expensive first, Not matched last; the cost is null when none of its models has a price.</summary>
    public List<(string Id, decimal? Cost)> Costs(IEnumerable<AppUsage> apps) =>
        [.. apps.SelectMany(a => a.Result.Buckets.Select(b => (Id: Of(a, b.Model), Bucket: b))).GroupBy(p => p.Id)
            .Select(g => (Id: g.Key, Cost: AppUsage.CostOf(g.Select(p => p.Bucket)), Tokens: g.Sum(p => p.Bucket.Input + p.Bucket.Output + p.Bucket.CacheWrite)))
            .OrderBy(g => g.Id == NotMatched).ThenByDescending(g => g.Cost ?? 0).ThenByDescending(g => g.Tokens).Select(g => (g.Id, g.Cost))];

    /// <summary>
    /// The use without the models of <paramref name="off"/>, most tokens first; apps with nothing left are gone. A session stays while one of its models does.
    /// Hours and sessions archived before their models were kept count only on days when every model of that app stays: nothing is guessed.
    /// </summary>
    public List<AppUsage> Without(IEnumerable<AppUsage> apps, IReadOnlySet<string> off) =>
        [.. apps.Select(a => Without(a, off)).Where(a => a.Result.Buckets.Count > 0).OrderByDescending(a => a.Tokens)];

    private AppUsage Without(AppUsage a, IReadOnlySet<string> off)
    {
        bool On(string model) => !off.Contains(Of(a, model));
        var r = a.Result;
        var buckets = r.Buckets.Where(b => On(b.Model)).ToList();
        if (buckets.Count == r.Buckets.Count)
        {
            return a;
        }

        var mixed = r.Buckets.Where(b => !On(b.Model)).Select(b => b.Day).ToHashSet();
        var all = r.Spans ?? [];
        var spans = all.Where(s => s.Models == null ? !mixed.Contains(DateOnly.FromDateTime(s.Start)) : s.Models.Split('\n').Any(On)).ToList();
        var left = spans.Select(s => s.Path).ToHashSet(StringComparer.OrdinalIgnoreCase);
        return a with
        {
            Result = r with
            {
                Buckets = buckets,
                Sessions = buckets.Count == 0 ? 0 : Math.Max(1, r.Sessions - (all.Count - spans.Count)),
                Hours = [.. (r.Hours ?? []).Where(h => h.Model == null ? !mixed.Contains(h.Day) : On(h.Model))],
                Spans = spans,
                Edits = [.. (r.Edits ?? []).Where(e => left.Contains(e.Session))]
            }
        };
    }
}
