// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using AiStackprint.Services;
using AiStackprint.Ui;

using Avalonia.Controls;
using Avalonia.Headless.XUnit;

using Xunit;

namespace AiStackprint.App.Tests;

/// <summary>Models › Providers: made-up logs and config files of two apps, one through a gateway.</summary>
public sealed partial class ScreenshotTests
{
    [AvaloniaFact]
    public void Models_providers_screenshots()
    {
        Assert.SkipUnless(_out != null, "Set STACKPRINT_SHOTS to a folder to write screenshots.");
        using var home = new FakeHome();
        var logs = Directory.CreateDirectory(Path.Combine(_tmp, "providers-logs")).FullName;
        for (var i = 0; i < 6; i++)
        {
            File.WriteAllText(Path.Combine(logs, $"p{i}.jsonl"), Session(i));   // claude-opus-5-5
        }

        var config = Path.Combine(_tmp, "providers-settings.json");
        File.WriteAllText(config, """{ "model": "claude-sonnet-4-5", "fallbackModel": "my-finetune-v2" }""");
        var toml = Path.Combine(_tmp, "providers-config.toml");
        File.WriteAllText(toml, "model = \"gpt-5-codex\"\nmodel_reasoning_effort = \"high\"\n");
        foreach (var theme in _themes)
        {
            Style(theme);
            var s = State();
            s.State = new UiState { ModelsTab = "Providers" };
            var claude = AppCatalog.BuiltIn().Single(a => a.Id == "claude-code");
            claude.Logs = [new LogSource { Path = logs, Pattern = "*.jsonl", Format = "claude-session" }];
            var codex = new AppDefinition { Id = "codex", Name = "Codex CLI" };
            s.Defs = [claude, codex];
            s.Apps = [new AppInfo("claude-code", "Claude Code", "agent", null, true, null), new AppInfo("codex", "Codex CLI", "agent", null, true, null)];
            s.Items = [new Item("Config", "settings.json", "", "", "User", config) { App = "claude-code" }, new Item("Config", "config.toml", "", "", "User", toml) { App = "codex" }];
            var w = new Window { Width = 1280, Height = 1000 };
            var x = new Ctx(s, w, _ => { }, () => { })
            {
                Limits = new LimitsService(() => s.Settings),
                Keys = () => new KeyScan(_tmp, (_, _) => false, OperatingSystem.IsWindows()),
                Routes = () => new RouteScan(_tmp, n => n == "ANTHROPIC_BASE_URL" ? "https://gateway.example.com/v1" : null)
            };
            var file = Path.Combine(_tmp, "providers-models.json");
            var data = new System.Text.Json.Nodes.JsonObject();
            var edits = new ModelEdits(() => ModelCatalog.Rows(data, file), (k, v) => ModelCatalog.Save(data, file, k, v), (k, f) => ModelCatalog.Reset(file, k, f));
            w.Content = new Border { Child = new ModelsView(x, edits, _ => { }).Build(null) }.Themed(Border.BackgroundProperty, W.MainKey);
            w.Show();
            Ui.WaitUntil(() => Ui.Texts(w).Contains("Not matched · 1"));
            Shot(w, $"models-providers-{theme.ToLowerInvariant()}");
            w.Close();
        }
    }
}
