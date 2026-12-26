// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Text.Json;

using AiStackprint.Models;

namespace AiStackprint.Services;

/// <summary>
/// Models › Providers: apps and models grouped by the model's maker (the model data's provider, found as Usage prices a name), with the route as a
/// label. Models come from the usage logs and from config values of keys named like "model" (<see cref="ModelRetirement.Pinned"/>); routes from a
/// model name's prefix and the app's <see cref="RouteScan"/>. Read-only; nothing is saved or sent.
/// </summary>
public static class Providers
{
    public const string Local = "local", Custom = "custom";
    public const string Logs = "logs";

    /// <summary>A provider id as shown: OpenAI, xAI, Google, Local, Added by you.</summary>
    public static Phrase Name(string id) => id.ToLowerInvariant() switch
    {
        "openai" => Phrase.Raw("OpenAI"),
        "xai" => Phrase.Raw("xAI"),
        "deepseek" => Phrase.Raw("DeepSeek"),
        "gemini" => Phrase.Raw("Google"),
        Local => Phrase.Of("provider.local"),
        Custom => Phrase.Of("provider.custom"),
        "" => Phrase.Raw(id),
        _ => Phrase.Raw(char.ToUpperInvariant(id[0]) + id[1..])
    };

    /// <summary>
    /// Providers in color order, shared by Models › Value and Providers so a provider keeps its color: most models in the model data first, then
    /// the ones it does not list (Local, Added by you).
    /// </summary>
    public static List<string> Order(ModelTable table) =>
        [.. table.Models.Values.GroupBy(m => m.Provider.ToLowerInvariant()).Where(g => g.Key != Custom).OrderByDescending(g => g.Count())
            .ThenBy(g => g.Key, StringComparer.Ordinal).Select(g => g.Key), Local, Custom];

    /// <summary>The route a model name's prefix names (<c>bedrock/</c>, a Bedrock id such as <c>us.anthropic.…</c>, <c>vertex_ai/</c>, <c>openrouter/</c>, <c>ollama/</c>).</summary>
    public static ProviderRoute? RouteOf(string model)
    {
        var m = model.ToLowerInvariant();
        if (m.StartsWith("ollama/") || m.StartsWith("ollama_chat/"))
        {
            return new(Phrase.Raw("Ollama"), true);
        }

        if (m.StartsWith("bedrock/") || System.Text.RegularExpressions.Regex.IsMatch(m, @"^((us|eu|apac|global)\.)?anthropic\."))
        {
            return new(Phrase.Of("provider.through", ("name", "Bedrock")), false);
        }

        return m.StartsWith("vertex_ai/") ? new(Phrase.Of("provider.through", ("name", "Vertex")), false) : m.StartsWith("openrouter/") ? new(Phrase.Of("provider.through", ("name", "openrouter.ai")), false) : null;
    }

    /// <summary>The provider id of a model name as an app logs or names it; null when the model data has none for it (Not matched).</summary>
    /// <param name="localApp">The app sends its requests to this computer (<see cref="RouteScan.Of"/>): a name the model data does not know is Local.</param>
    public static string? Of(string model, ModelTable? table, bool localApp) =>
        RouteOf(model)?.Local == true ? Local
        : (ModelCatalog.InfoKey(model, table) == null ? null : ModelCatalog.Info(model, table)?.Provider.ToLowerInvariant()) ?? (localApp ? Local : null);

    /// <param name="home">Shortens config paths to <c>~/…</c>.</param>
    public static ProviderMap Build(IEnumerable<AppDefinition> apps, IEnumerable<AppUsage> usage, IEnumerable<Item> items, Func<AppDefinition, IReadOnlyList<KeyRow>> keys,
        RouteScan routes, ModelTable? table, string home)
    {
        var byApp = usage.GroupBy(u => u.App.Id).ToDictionary(g => g.Key, g => g.SelectMany(u => u.Result.Buckets).ToList());
        var configs = items.Where(i => i.Kind == "Config").ToLookup(i => i.App);
        var groups = new Dictionary<string, (Dictionary<string, ProviderApp> Apps, Dictionary<string, Seen> Models)>();
        var unmatched = new Dictionary<string, Seen>(StringComparer.OrdinalIgnoreCase);
        foreach (var app in apps)
        {
            var seen = SeenBy(byApp.GetValueOrDefault(app.Id) ?? [], configs[app.Id], home);
            if (seen.Count == 0)
            {
                continue;
            }

            var appRoute = routes.Of(app);
            var hows = keys(app).Where(r => r.Now is not (KeyScan.NotSet or KeyScan.NotRead)).Select(r => r.Label).Distinct().ToList();
            foreach (var (raw, s) in seen)
            {
                var route = RouteOf(raw);
                var key = route?.Local == true ? null : ModelCatalog.InfoKey(raw, table);
                var provider = Of(raw, table, appRoute?.Local == true);
                if (provider == null)
                {
                    if (s.Logged || LooksLikeModel(raw))
                    {
                        Add(unmatched, raw, s);
                    }
                    continue;
                }

                if (!groups.TryGetValue(provider, out var g))
                {
                    groups[provider] = g = ([], new(StringComparer.OrdinalIgnoreCase));
                }

                Add(g.Models, key ?? Bare(raw), s);
                var label = route?.Label ?? appRoute?.Label;
                g.Apps[app.Id] = g.Apps.TryGetValue(app.Id, out var had) && had.Route != null && !had.Route.Equals(label)
                    ? had with { Route = RouteScan.Direct.Equals(had.Route) ? label : had.Route }
                    : new(app.Id, app.Name, hows, label);
            }
        }

        var list = groups.Select(kv => new ProviderGroup(kv.Key, Name(kv.Key), [.. kv.Value.Apps.Values.OrderBy(a => a.AppName, StringComparer.CurrentCultureIgnoreCase)],
                Models(kv.Value.Models)))
            .OrderByDescending(g => g.Tokens).ThenByDescending(g => g.Models.Count).ThenBy(g => g.Name.English, StringComparer.CurrentCultureIgnoreCase).ToList();
        return new(list, Models(unmatched));
    }

    private static List<ProviderModel> Models(Dictionary<string, Seen> seen) =>
        [.. seen.Select(kv => new ProviderModel(kv.Key, [.. kv.Value.Where], kv.Value.Tokens, kv.Value.Cost))
            .OrderByDescending(m => m.Tokens).ThenBy(m => m.Name, StringComparer.OrdinalIgnoreCase)];

    private static void Add(Dictionary<string, Seen> into, string name, Seen s)
    {
        if (!into.TryGetValue(name, out var had))
        {
            into[name] = had = new();
        }

        foreach (var w in s.Where.Where(w => !had.Where.Contains(w)))
        {
            had.Where.Add(w);
        }
        had.Tokens += s.Tokens;
        had.Cost = s.Cost == null ? had.Cost : (had.Cost ?? 0) + s.Cost;
        had.Logged |= s.Logged;
    }

    /// <summary>The model names an app used (its logs in the period) or names in its config files.</summary>
    private static Dictionary<string, Seen> SeenBy(List<UsageBucket> buckets, IEnumerable<Item> configs, string home)
    {
        var seen = new Dictionary<string, Seen>(StringComparer.OrdinalIgnoreCase);
        foreach (var g in buckets.Where(b => b.Model.Length > 0).GroupBy(b => b.Model, StringComparer.OrdinalIgnoreCase))
        {
            seen[g.Key] = new() { Where = [Logs], Tokens = g.Sum(b => b.Input + b.Output + b.CacheWrite), Cost = AppUsage.CostOf(g), Logged = true };
        }

        foreach (var c in configs.Where(i => Path.GetExtension(i.Path).ToLowerInvariant() is ".json" or ".jsonc" or ".toml" && File.Exists(i.Path)))
        {
            List<string> pinned;
            try
            {
                pinned = [.. ModelRetirement.Pinned(ContextBudget.ReadText(c.Path), c.Path.EndsWith(".toml", StringComparison.OrdinalIgnoreCase))];
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException) { continue; }

            var where = ProjectStore.ToFile(c.Path, home);
            foreach (var m in pinned.Select(p => p.Trim()).Where(p => p.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase))
            {
                if (!seen.TryGetValue(m, out var s))
                {
                    seen[m] = s = new();
                }

                if (!s.Where.Contains(where))
                {
                    s.Where.Add(where);
                }
            }
        }
        return seen;
    }

    /// <summary>A config value that may be a model name: one word with a digit, not a path or URL (keys named like "model" also hold efforts and flags).</summary>
    internal static bool LooksLikeModel(string value) =>
        value.Length is >= 3 and <= 80 && value.Any(char.IsDigit) && value.Any(char.IsLetter) && !value.Any(char.IsWhiteSpace)
        && !value.Contains("://") && value[0] is not ('/' or '.' or '~' or '\\') && !(value.Length > 1 && value[1] == ':');

    /// <summary>A name without a route prefix such as <c>ollama/</c>.</summary>
    private static string Bare(string raw) => raw.IndexOf('/') is var i and > 0 && RouteOf(raw) != null ? raw[(i + 1)..] : raw;

    private sealed class Seen
    {
        public List<string> Where { get; init; } = [];
        public long Tokens { get; set; }
        public decimal? Cost { get; set; }
        public bool Logged { get; set; }
    }
}
