// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using AiStackprint.Services;

using Xunit;

namespace AiStackprint.Core.Tests;

/// <summary>Routes of the other apps: the .env, YAML and TOML readers, a * in a json path, and each app's own settings (the real definitions in apps.json).</summary>
public sealed class RouteFilesTests : IDisposable
{
    private readonly string _home = Directory.CreateTempSubdirectory("sp-routes-").FullName;
    private readonly Dictionary<string, string> _env = [];

    public void Dispose() => Directory.Delete(_home, true);

    private RouteScan Scan() => new(_home, n => _env.GetValueOrDefault(n));

    private static AppDefinition App(string id) => AppCatalog.BuiltIn().Single(a => a.Id == id);

    private void Write(string rel, string text)
    {
        var path = Path.Combine(_home, rel);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, text);
    }

    [Fact]
    public void DotEnv_reads_a_name_with_export_quotes_and_a_comment()
    {
        const string Text = "# my keys\nexport OPENAI_API_BASE=\"https://gw.example.com/v1\"  \nOTHER=1\nOPENAI_API_KEY=sk-secret # not read here\n";
        Assert.Equal("https://gw.example.com/v1", RouteFiles.DotEnv(Text, "OPENAI_API_BASE"));
        Assert.Equal("sk-secret", RouteFiles.DotEnv(Text, "OPENAI_API_KEY"));
        Assert.Null(RouteFiles.DotEnv(Text, "openai_api_base"));   // a variable name is case sensitive
        Assert.Null(RouteFiles.DotEnv(Text, "MISSING"));
    }

    [Fact]
    public void Yaml_reads_a_top_level_key_in_any_case_and_skips_nested_ones()
    {
        const string Text = "GOOSE_PROVIDER: openai\nopenai_host: 'https://api.together.xyz'   # hosted\nextensions:\n  OPENAI_HOST: https://nested.example.com\n";
        Assert.Equal("https://api.together.xyz", RouteFiles.Yaml(Text, "OPENAI_HOST"));
        Assert.Equal("openai", RouteFiles.Yaml(Text, "goose_provider"));
        Assert.Null(RouteFiles.Yaml("extensions:\n  OPENAI_HOST: x\n", "OPENAI_HOST"));   // only the top level
    }

    [Fact]
    public void Toml_reads_a_top_level_key_a_table_key_and_the_provider_in_use()
    {
        const string Text = "model = \"gpt-5-codex\"\nmodel_provider = \"corp\"\nopenai_base_url = \"https://eu.example.com/v1\"\n\n[model_providers.corp]\nname = \"Corp\"\nbase_url = \"https://llm.corp.example/v1\"   # gateway\nenv_key = \"CORP_KEY\"\n\n[model_providers.\"other one\"]\nbase_url = \"https://other.example\"\n";
        Assert.Equal("https://eu.example.com/v1", RouteFiles.Toml(Text, "openai_base_url"));
        Assert.Equal("https://llm.corp.example/v1", RouteFiles.Toml(Text, "model_providers.corp.base_url"));
        Assert.Equal("https://llm.corp.example/v1", RouteFiles.Toml(Text, "model_providers.{model_provider}.base_url"));
        Assert.Equal("https://other.example", RouteFiles.Toml(Text, "model_providers.other one.base_url"));
        Assert.Null(RouteFiles.Toml("model = \"x\"\n", "model_providers.{model_provider}.base_url"));   // no provider chosen
        Assert.Null(RouteFiles.Toml("model_provider = \"gone\"\n[model_providers.corp]\nbase_url = \"https://x\"\n", "model_providers.{model_provider}.base_url"));
    }

    [Fact]
    public void Codex_a_chosen_provider_wins_over_the_built_in_redirect_and_only_the_host_is_kept()
    {
        Write(".codex/config.toml", "model_provider = \"corp\"\nopenai_base_url = \"https://eu.example.com/v1\"\n[model_providers.corp]\nbase_url = \"https://me:s3cret@llm.corp.example:8443/v1/secret?k=1\"\nenv_key = \"CORP_KEY\"\n");
        var route = Scan().Of(App("codex-cli"));
        Assert.Equal(new ProviderRoute(Phrase.Of("provider.through", ("name", "llm.corp.example:8443")), false), route);

        Write(".codex/config.toml", "openai_base_url = \"https://eu.example.com/v1\"\n");
        Assert.Equal("through eu.example.com", Scan().Of(App("codex-cli"))!.Label.English);
        Write(".codex/config.toml", "model = \"gpt-5\"\n");
        Assert.Equal(RouteScan.Direct, Scan().Of(App("codex-cli"))!.Label);
        _env["OPENAI_BASE_URL"] = "https://nobody.documented.this";   // not a documented Codex setting: not read
        Assert.Equal(RouteScan.Direct, Scan().Of(App("codex-cli"))!.Label);
    }

    [Fact]
    public void Gemini_a_gateway_host_or_the_vertex_switch()
    {
        Assert.Equal(RouteScan.Direct, Scan().Of(App("gemini-cli"))!.Label);
        _env["GOOGLE_GENAI_USE_VERTEXAI"] = "true";
        Assert.Equal("through Vertex", Scan().Of(App("gemini-cli"))!.Label.English);
        _env["GOOGLE_GENAI_USE_VERTEXAI"] = "false";
        Assert.Equal(RouteScan.Direct, Scan().Of(App("gemini-cli"))!.Label);
        _env["GOOGLE_GEMINI_BASE_URL"] = "https://ai.example.com/google-ai-studio";
        Assert.Equal("through ai.example.com", Scan().Of(App("gemini-cli"))!.Label.English);
    }

    [Fact]
    public void OpenCode_one_route_per_provider_from_either_schema_and_the_first_for_the_tab()
    {
        Write(".config/opencode/opencode.json", """
            // OpenCode allows comments
            { "provider": { "openrouter": { "options": { "baseURL": "https://openrouter.ai/api/v1" } },
                            "anthropic": { "options": { "apiKey": "sk-secret" } },
                            "local": { "options": { "baseURL": "http://localhost:11434/v1" } } },
              "providers": { "corp": { "settings": { "baseURL": "https://gateway.corp.example/v2" } } } }
            """);
        var each = Scan().PerProvider(App("opencode"));
        Assert.Equal(["corp", "local", "openrouter"], each.Select(e => e.Id));
        Assert.Equal(["through gateway.corp.example", "localhost:11434 (Ollama)", "through openrouter.ai"], each.Select(e => e.Route.Label.English));
        Assert.Equal("through openrouter.ai", Scan().Of(App("opencode"))!.Label.English);   // the first found in file order
        Assert.Empty(Scan().PerProvider(App("claude-code")));
    }

    [Fact]
    public void Goose_reads_its_host_from_the_variable_or_the_config_in_any_case()
    {
        Write(".config/goose/config.yaml", "GOOSE_PROVIDER: openai\nOPENAI_HOST: http://localhost:3000\n");
        Assert.Equal("localhost:3000 (local)", Scan().Of(App("goose"))!.Label.English);
        Write(".config/goose/config.yaml", "goose_provider: openai\nopenai_host: https://api.together.xyz\n");
        Assert.Equal("through api.together.xyz", Scan().Of(App("goose"))!.Label.English);
        _env["OPENAI_HOST"] = "https://env.example.com";
        Assert.Equal("through env.example.com", Scan().Of(App("goose"))!.Label.English);   // a variable wins, as Goose does
    }

    [Fact]
    public void Aider_reads_the_variable_the_home_env_file_and_its_yaml()
    {
        Assert.Equal(RouteScan.Direct, Scan().Of(App("aider"))!.Label);
        Write(".aider.conf.yml", "openai-api-base: https://yaml.example.com/v1\nmodel: openai/x\n");
        Assert.Equal("through yaml.example.com", Scan().Of(App("aider"))!.Label.English);
        Write(".env", "OPENAI_API_BASE=https://dotenv.example.com/v1\n");
        Assert.Equal("through dotenv.example.com", Scan().Of(App("aider"))!.Label.English);
        _env["OPENAI_API_BASE"] = "https://env.example.com/v1";
        Assert.Equal("through env.example.com", Scan().Of(App("aider"))!.Label.English);
    }

    [Fact]
    public void A_file_over_the_limit_or_one_that_is_not_json_gives_no_route_and_no_error()
    {
        Write(".config/opencode/opencode.json", "{ not json");
        Assert.Equal(RouteScan.Direct, Scan().Of(App("opencode"))!.Label);
        Write(".aider.conf.yml", "openai-api-base: https://x.example.com\n" + new string('#', (int)RouteFiles.MaxBytes));
        Assert.Equal(RouteScan.Direct, Scan().Of(App("aider"))!.Label);
    }

    [Fact]
    public void Every_unconfirmed_setting_says_so_in_its_notes()
    {
        var third = new (string App, string Name)[] { ("gemini-cli", "GOOGLE_GEMINI_BASE_URL"), ("gemini-cli", "GOOGLE_GENAI_USE_VERTEXAI"), ("aider", "ANTHROPIC_BASE_URL") };
        foreach (var (app, name) in third)
        {
            var source = App(app).Routes.Single(r => r.Names.Contains(name));
            Assert.Contains("unconfirmed", source.Notes, StringComparison.Ordinal);
        }
    }
}
