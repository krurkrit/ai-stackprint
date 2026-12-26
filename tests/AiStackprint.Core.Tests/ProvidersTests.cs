// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using AiStackprint.Services;
using Xunit;

namespace AiStackprint.Core.Tests;

/// <summary>Models › Providers: apps and models by the model's maker, routes as labels (<see cref="Providers"/>, <see cref="RouteScan"/>).</summary>
public sealed class ProvidersTests : IDisposable
{
    private readonly string _home = Path.Combine(Path.GetTempPath(), "sp-providers-" + Guid.NewGuid().ToString("N"));
    private readonly Dictionary<string, string> _env = [];

    public ProvidersTests() => Directory.CreateDirectory(_home);

    public void Dispose() => Directory.Delete(_home, true);

    private RouteScan Routes() => new(_home, n => _env.GetValueOrDefault(n));

    private static readonly ModelTable Table = new()
    {
        Models =
        {
            ["claude-sonnet-4-5"] = new ModelInfo { Provider = "anthropic", Price = new() { Input = 3, Output = 15 } },
            ["gpt-5-codex"] = new ModelInfo { Provider = "openai" },
            ["gpt-5"] = new ModelInfo { Provider = "openai" },
            ["my-model-1"] = new ModelInfo { Provider = "custom" },
        }
    };

    private static AppDefinition Claude() => AppCatalog.BuiltIn().Single(a => a.Id == "claude-code");

    private static AppUsage Used(AppDefinition app, params (string Model, long Tokens)[] models) =>
        new(app, new UsageResult([.. models.Select(m => new UsageBucket(new DateOnly(2026, 12, 1), m.Model, "p", m.Tokens, 0, 0, 0, 0, 1, 0))], 1, 1, false));

    private Item Config(string app, string rel, string text)
    {
        var path = Path.Combine(_home, rel);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, text);
        return new Item("Config", Path.GetFileName(path), "", "", "User", path) { App = app };
    }

    private ProviderMap Build(IEnumerable<AppDefinition> apps, IEnumerable<AppUsage> usage, params Item[] items) =>
        Providers.Build(apps, usage, items, _ => [], Routes(), Table, _home);

    [Fact]
    public void Models_from_logs_and_configs_group_by_maker_most_tokens_first()
    {
        var codex = new AppDefinition { Id = "codex", Name = "Codex CLI" };
        var map = Build([Claude(), codex], [Used(Claude(), ("claude-sonnet-4-5-20250929", 100)), Used(codex, ("gpt-5-codex", 500))],
            Config("codex", ".codex/config.toml", "model = \"gpt-5\"\nmodel_reasoning_effort = \"high\"\n"));

        Assert.Equal(["openai", "anthropic"], map.Groups.Select(g => g.Id));
        var openai = map.Groups[0];
        Assert.Equal("OpenAI", openai.Name.English);
        Assert.Equal(["gpt-5-codex", "gpt-5"], openai.Models.Select(m => m.Name));
        Assert.Equal([Providers.Logs], openai.Models[0].Where);
        Assert.Equal(["~/.codex/config.toml"], openai.Models[1].Where.Select(w => w.Replace('\\', '/')));
        Assert.Equal(0, openai.Models[1].Tokens);
        Assert.Equal("claude-sonnet-4-5", map.Groups[1].Models.Single().Name);   // the logged name is shown as the model data's key
        Assert.Equal(0.0003m, map.Groups[1].Cost);
        Assert.Empty(map.NotMatched);   // "high" is a reasoning effort, not a model
    }

    [Fact]
    public void A_bedrock_model_id_stays_under_anthropic_with_a_route()
    {
        var map = Build([Claude()], [Used(Claude(), ("us.anthropic.claude-sonnet-4-5-20250929-v1:0", 10))]);

        var g = Assert.Single(map.Groups);
        Assert.Equal("anthropic", g.Id);
        Assert.Equal("through Bedrock", Assert.Single(g.Apps).Route!.English);
    }

    [Fact]
    public void The_apps_switch_and_base_url_give_its_route_and_direct_when_none_is_set()
    {
        Assert.Equal(RouteScan.Direct, Routes().Of(Claude())!.Label);
        Assert.Null(Routes().Of(new AppDefinition { Id = "x" }));   // lists no routes: not known

        _env["CLAUDE_CODE_USE_BEDROCK"] = "1";
        Assert.Equal("through Bedrock", Routes().Of(Claude())!.Label.English);

        _env["CLAUDE_CODE_USE_BEDROCK"] = "0";
        File.WriteAllText(Path.Combine(Directory.CreateDirectory(Path.Combine(_home, ".claude")).FullName, "settings.json"),
            """{ "env": { "ANTHROPIC_BASE_URL": "https://gateway.example.com/v1" } }""");
        Assert.Equal("through gateway.example.com", Routes().Of(Claude())!.Label.English);
    }

    [Fact]
    public void A_base_url_keeps_only_its_host_and_port()
    {
        var r = RouteScan.Host("https://user:s3cret@proxy.example.com:8443/path/x?key=abc123");
        Assert.Equal("through proxy.example.com:8443", r!.Label.English);
        Assert.DoesNotContain("s3cret", r.Label.English);
        Assert.DoesNotContain("abc123", r.Label.English);
        Assert.DoesNotContain("path", r.Label.English);

        var local = RouteScan.Host("http://localhost:11434");
        Assert.Equal("localhost:11434 (Ollama)", local!.Label.English);
        Assert.True(local.Local);
        Assert.Null(RouteScan.Host("not a url"));
    }

    [Fact]
    public void Local_models_go_to_local_and_unknown_names_to_not_matched()
    {
        var goose = new AppDefinition { Id = "goose", Name = "Goose" };
        var map = Build([goose], [Used(goose, ("ollama/qwen3-coder:30b", 5), ("my-finetune-v2", 3))]);

        var local = Assert.Single(map.Groups);
        Assert.Equal(Providers.Local, local.Id);
        Assert.Equal("qwen3-coder:30b", Assert.Single(local.Models).Name);
        Assert.Equal("Ollama", Assert.Single(local.Apps).Route!.English);
        Assert.Equal("my-finetune-v2", Assert.Single(map.NotMatched).Name);
    }

    [Fact]
    public void An_app_pointing_at_a_local_host_puts_its_unknown_models_under_local()
    {
        _env["ANTHROPIC_BASE_URL"] = "http://127.0.0.1:4000";
        var map = Build([Claude()], [Used(Claude(), ("claude-sonnet-4-5", 1), ("some-local-7b", 1))]);

        Assert.Equal(["anthropic", "local"], map.Groups.Select(g => g.Id).Order(StringComparer.Ordinal));
        Assert.Equal("127.0.0.1:4000 (local)", map.Groups.Single(g => g.Id == "anthropic").Apps.Single().Route!.English);
        Assert.Empty(map.NotMatched);
    }

    [Fact]
    public void Your_own_models_have_their_own_group_and_the_color_order_is_shared()
    {
        var map = Build([Claude()], [Used(Claude(), ("my-model-1", 1))]);
        Assert.Equal("Added by you", Assert.Single(map.Groups).Name.English);

        Assert.Equal(["openai", "anthropic", Providers.Local, Providers.Custom], Providers.Order(Table));
        Assert.Equal("Google", Providers.Name("gemini").English);
    }

    [Theory]
    [InlineData("gpt-5", true)]
    [InlineData("high", false)]
    [InlineData("~/models/a1", false)]
    [InlineData("https://x.io/m1", false)]
    [InlineData("two words 1", false)]
    public void A_config_value_counts_as_a_model_name_only_when_it_looks_like_one(string value, bool model) =>
        Assert.Equal(model, Providers.LooksLikeModel(value));
}
