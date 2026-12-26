// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using AiStackprint.Services;

using Xunit;

namespace AiStackprint.Core.Tests;

/// <summary>The Provider filter: what is left of a usage read, and the providers of an app.</summary>
public class ProviderUseTests
{
    private const string Opus = "claude-opus-5-5", Gpt = "gpt-5";
    private static readonly DateOnly _day = new(2026, 12, 1);

    private static readonly ModelTable _table = new()
    {
        Models =
        {
            [Opus] = new ModelInfo { Provider = "anthropic", Price = new() { Input = 10, Output = 10 } },
            [Gpt] = new ModelInfo { Provider = "openai", Price = new() { Input = 1, Output = 1 } }
        }
    };

    private static readonly RouteScan _routes = new(Path.GetTempPath(), _ => null);

    private static UsageBucket Bucket(string model, DateOnly? day = null) => new(day ?? _day, model, "p", 1_000_000, 0, 0, 0, 0, 1, 0, model == "own" ? null : 1);

    private static SessionUse Session(string path, string? models, int day = 1) => new(path, "p", new(2026, 12, day, 9, 0, 0, DateTimeKind.Local), new(2026, 12, day, 10, 0, 0, DateTimeKind.Local), 5, 1, 60, models);

    private static AppUsage Mixed() => new(new AppDefinition { Id = "a" }, new UsageResult([Bucket(Opus), Bucket(Gpt), Bucket("own"), Bucket(Opus, _day.AddDays(1))], 4, 4, false,
        Hours: [new(_day, 9, 1, Opus), new(_day, 9, 2, Gpt), new(_day, 9, 4), new(_day.AddDays(1), 9, 8)],
        Spans: [Session("one", Opus), Session("both", Gpt + "\n" + Opus), Session("two", Gpt), Session("old", null, 2)],
        Edits: [new(_day, "p", "f", 1, 0, "one"), new(_day, "p", "f", 1, 0, "two")]));

    [Fact]
    public void Only_the_chosen_providers_use_is_left_in_every_part()
    {
        var use = new ProviderUse(_table, new HashSet<string>());

        var r = use.Without([Mixed()], new HashSet<string> { "openai", ProviderUse.NotMatched }).Single().Result;

        Assert.All(r.Buckets, b => Assert.Equal(Opus, b.Model));
        Assert.Equal([1L, 8L], r.Hours!.Select(h => h.Tokens));   // the hour with no model counts only on the day that is all Anthropic
        Assert.Equal(["one", "both", "old"], r.Spans!.Select(s => s.Path));
        Assert.Equal(3, r.Sessions);
        Assert.Equal("one", Assert.Single(r.Edits!).Session);
    }

    [Fact]
    public void An_app_with_nothing_left_is_gone_and_one_with_all_left_is_untouched()
    {
        var use = new ProviderUse(_table, new HashSet<string>());
        var a = Mixed();

        Assert.Empty(use.Without([a], new HashSet<string> { "openai", "anthropic", "" }));
        Assert.Same(a, use.Without([a], new HashSet<string> { "google" }).Single());
    }

    [Fact]
    public void Providers_are_offered_with_their_cost_and_Not_matched_last()
    {
        Assert.Equal([("anthropic", 2m), ("openai", 1m), ("", null)], new ProviderUse(_table, new HashSet<string>()).Costs([Mixed()]));
        Assert.Contains("local", new ProviderUse(_table, new HashSet<string> { "a" }).Costs([Mixed()]).Select(c => c.Id));   // an app that asks this computer
    }

    [Fact]
    public void An_apps_providers_say_how_they_are_known_and_are_never_guessed()
    {
        AppDefinition a = new() { Id = "a" }, account = new() { Id = "a@work", AccountOf = "a" }, ollama = new() { Id = "o", RunsModels = true }, editor = new() { Id = "e" };
        var usage = new[] { new AppUsage(account, new UsageResult([Bucket(Gpt)], 1, 1, false)) };

        var r = AppProviders.Of([a, account, ollama, editor], usage, [], _routes, _table, "");

        Assert.Equal(["a", "e", "o"], r.Keys.Order());
        string Said(string id) => string.Join(",", r[id].Ids) + ": " + r[id].From;
        Assert.Equal("openai: sessions, 30 days", Said("a"));
        Assert.Equal("local: the app itself", Said("o"));
        Assert.Equal(": no model names in its files", Said("e"));
    }
}
