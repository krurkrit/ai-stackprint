// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using AiStackprint.Services;
using AiStackprint.Ui;

using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;

using Xunit;

namespace AiStackprint.App.Tests;

/// <summary>Models › Providers and an app's Provider card, on a made-up environment and config file (never the real ones).</summary>
public sealed class ProvidersViewTests : IDisposable
{
    private readonly string _dir = Directory.CreateTempSubdirectory("providers-ui-").FullName;

    private static readonly System.Text.Json.Nodes.JsonObject _data = [];
    private string Models => Path.Combine(_dir, "models.json");   // not the real one

    public void Dispose() => Directory.Delete(_dir, true);

    private (Window W, Ctx X) Host(UiState? state = null)
    {
        var config = Path.Combine(_dir, "settings.json");
        File.WriteAllText(config, """{ "model": "claude-sonnet-4-5", "fallbackModel": "my-finetune-v2" }""");
        var defs = AppCatalog.BuiltIn().Where(a => a.Id == "claude-code").ToList();
        var s = new AppState
        {
            Defs = defs,
            Apps = [.. defs.Select(d => new AppInfo(d.Id, d.Name, d.Category, null, true, null))],
            Items = [new Item("Config", "settings.json", "", "", "User", config) { App = "claude-code" }],
            State = state ?? new UiState()
        };
        var w = new Window { Width = 1300, Height = 900 };
        var x = new Ctx(s, w, _ => { }, () => { })
        {
            Limits = new LimitsService(() => s.Settings),
            Keys = () => new KeyScan(_dir, (_, _) => false, OperatingSystem.IsWindows()),
            Routes = () => new RouteScan(_dir, n => n == "ANTHROPIC_BASE_URL" ? "https://me:s3cret@gw.example.com/v1?key=abc" : null)
        };
        w.Show();
        return (w, x);
    }

    [AvaloniaFact]
    public void The_providers_tab_groups_models_by_maker_with_the_route_host_only()
    {
        var (w, x) = Host(new UiState { ModelsTab = "Providers" });
        w.Content = new ModelsView(x, new ModelEdits(() => ModelCatalog.Rows(_data, Models), (k, v) => ModelCatalog.Save(_data, Models, k, v), (k, f) => ModelCatalog.Reset(Models, k, f)), _ => { }).Build();
        Ui.WaitUntil(() => Ui.Texts(w).Contains("Anthropic"));

        var texts = Ui.Texts(w);
        Assert.Contains("claude-sonnet-4-5", texts);
        Assert.Contains("through gw.example.com", texts);
        Assert.Contains("Not matched · 1", texts);
        Assert.Contains("my-finetune-v2", texts);
        Assert.DoesNotContain(texts, t => t.Contains("s3cret") || t.Contains("abc") || t.Contains("/v1"));
    }

    [AvaloniaFact]
    public void An_apps_page_has_a_provider_card_that_opens_the_tab()
    {
        var (w, x0) = Host();
        var opened = false;
        var x = new Ctx(x0.S, w, _ => { }, () => { })
        {
            Limits = x0.Limits,
            Keys = x0.Keys,
            Routes = x0.Routes,
            ShowProviders = () => opened = true
        };
        w.Content = new AppDetailView(x).Build("claude-code");
        Ui.WaitUntil(() => Ui.Texts(w).Contains("Anthropic"));
        Assert.Contains("Provider", Ui.Texts(w));
        Assert.Contains("through gw.example.com", Ui.Texts(w));

        Ui.Click(w.GetVisualDescendants().OfType<Button>().Last(b => Ui.Texts(b).Contains("Every app")));   // the Keys card's comes first
        Dispatcher.UIThread.RunJobs();
        Assert.True(opened);
    }

    [AvaloniaFact]
    public void An_app_with_a_base_url_per_provider_lists_them_on_its_card_and_shows_no_value_beyond_the_host()
    {
        Directory.CreateDirectory(Path.Combine(_dir, ".config", "opencode"));
        File.WriteAllText(Path.Combine(_dir, ".config", "opencode", "opencode.json"),
            """{ "provider": { "openrouter": { "options": { "baseURL": "https://me:s3cret@openrouter.ai/api/v1?k=1" } }, "local": { "options": { "baseURL": "http://localhost:11434/v1" } } } }""");
        var (w, x0) = Host();
        var defs = AppCatalog.BuiltIn().Where(a => a.Id == "opencode").ToList();
        x0.S.Defs = defs;
        x0.S.Apps = [.. defs.Select(d => new AppInfo(d.Id, d.Name, d.Category, null, true, null))];
        x0.S.Items = [];
        var x = new Ctx(x0.S, w, _ => { }, () => { })
        {
            Limits = x0.Limits,
            Keys = x0.Keys,
            Routes = () => new RouteScan(_dir, _ => null)
        };
        w.Content = new AppDetailView(x).Build("opencode");
        Ui.WaitUntil(() => Ui.Texts(w).Contains("Routes by provider, from its config"));
        var texts = Ui.Texts(w);
        Assert.Contains("openrouter", texts);
        Assert.Contains("through openrouter.ai", texts);
        Assert.Contains("localhost:11434 (Ollama)", texts);
        Assert.DoesNotContain(texts, t => t.Contains("s3cret") || t.Contains("/api") || t.Contains("k=1"));
        w.Close();
    }
}
