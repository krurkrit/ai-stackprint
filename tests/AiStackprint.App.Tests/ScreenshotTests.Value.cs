// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Text.Json.Nodes;

using AiStackprint.Models;
using AiStackprint.Services;
using AiStackprint.Ui;

using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;

using Xunit;

namespace AiStackprint.App.Tests;

public sealed partial class ScreenshotTests
{
    // made-up models: [name, provider, input, output, score]
    private static readonly (string Name, string Provider, double Input, double Output, double Score)[] _valueModels =
    [
        ("claude-fable-5-1", "anthropic", 15, 40, 71), ("claude-opus-5-5", "anthropic", 8, 24, 68), ("claude-sonnet-5-5", "anthropic", 3, 15, 62), ("claude-haiku-5-5", "anthropic", 1, 4, 48),
        ("gpt-6", "openai", 10, 30, 70), ("gpt-6-mini", "openai", 1, 5, 55), ("gpt-6-nano", "openai", 0.25, 1.2, 38), ("o5", "openai", 20, 60, 69), ("gpt-5-codex", "openai", 2, 15, 63),
        ("gemini-3-pro", "gemini", 3, 15, 66), ("gemini-3-flash", "gemini", 0.5, 1.5, 54), ("gemini-3-flash-lite", "gemini", 0.15, 0.6, 42),
        ("grok-5", "xai", 6, 18, 63), ("grok-5-mini", "xai", 0.8, 2.4, 47),
        ("mistral-large-3", "mistral", 2, 8, 51), ("mistral-small-4", "mistral", 0.3, 0.9, 36),
        ("deepseek-v4", "deepseek", 0.4, 1.2, 58), ("deepseek-r2", "deepseek", 0.8, 2.4, 61)
    ];

    [AvaloniaFact]
    public void Models_value_screenshots()
    {
        Assert.SkipUnless(_out != null, "Set STACKPRINT_SHOTS to a folder to write screenshots.");
        using var home = new FakeHome();
        var logs = Directory.CreateDirectory(Path.Combine(_tmp, "value-logs")).FullName;
        for (var i = 0; i < 6; i++)
        {
            File.WriteAllText(Path.Combine(logs, $"v{i}.jsonl"), Session(i));   // claude-opus-5-5: the model in your logs
        }

        var data = new JsonObject();
        foreach (var m in _valueModels)
        {
            data[m.Name] = new JsonObject
            {
                ["provider"] = m.Provider,
                ["price"] = new JsonObject { ["input"] = m.Input, ["output"] = m.Output }
            };
        }

        BenchmarkStore.Save([.. _valueModels.Select(m => new Benchmark(m.Name, m.Name, "", m.Score, null, null, null, null, null, null, ((3 * m.Input) + m.Output) / 40))], BenchmarkStore.CacheFile);
        var file = Path.Combine(_tmp, "models-value.json");
        var edits = new ModelEdits(() => ModelCatalog.Rows(data, file), (k, v) => ModelCatalog.Save(data, file, k, v), (k, f) => ModelCatalog.Reset(file, k, f));
        foreach (var theme in _themes)
        {
            Style(theme);
            var s = State();
            s.State = new UiState
            {
                ModelsTab = "Value",
                BenchmarkKey = "test-key",
                BenchmarkCheckedUtc = DateTime.UtcNow
            };
            s.Defs = [new AppDefinition { Id = "demo", Name = "Demo App", Logs = { new LogSource { Path = logs, Pattern = "*.jsonl", Format = "claude-session" } } }];
            s.Apps = [new AppInfo("demo", "Demo App", "agent", null, true, null)];
            s.Settings.BenchmarksEnabled = true;
            var w = new Window
            {
                Width = 1280,
                Height = 900
            };
            var x = Context(s, w);
            w.Content = new Border { Child = new ModelsView(x, edits, _ => { }).Build(null) }.Themed(Border.BackgroundProperty, W.MainKey);
            w.Show();
            Ui.WaitUntil(() => w.GetVisualDescendants().OfType<ValueChart>().Any());
            Ui.WaitUntil(() => Ui.Texts(w).Contains("claude-opus-5-5"));   // a row of "Models you used": it is in the made-up logs
            Shot(w, $"models-value-{theme.ToLowerInvariant()}");
            w.Close();
        }
    }
}
