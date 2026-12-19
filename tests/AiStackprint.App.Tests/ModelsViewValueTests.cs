// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Text.Json.Nodes;

using AiStackprint.Models;
using AiStackprint.Services;
using AiStackprint.Ui;

using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;

using Xunit;

namespace AiStackprint.App.Tests;

public sealed class ModelsViewValueTests : IDisposable
{
    private static readonly JsonObject _data = JsonNode.Parse("""
        {
          "alpha-1": { "provider": "anthropic", "price": { "input": 1, "output": 1 } },
          "alpha-2": { "provider": "anthropic", "price": { "input": 10, "output": 10 } },
          "beta-1": { "provider": "openai", "price": { "input": 100, "output": 100 } },
          "bargain-1": { "provider": "openai", "price": { "input": 10, "output": 10 } },
          "claude-opus-5-5": { "provider": "anthropic", "price": { "input": 10, "output": 10 } }
        }
        """)!.AsObject();

    private readonly FakeHome _home = new();
    private string File_ => Path.Combine(_home.Root, "models-edit.json");

    public void Dispose() => _home.Dispose();

    private static Benchmark Score(string slug, double score) => new(slug, slug, "", score, null, null, null, null, null, null, null);

    private Window Open(bool on)
    {
        if (on)
        {
            BenchmarkStore.Save([Score("alpha-1", 40), Score("alpha-2", 50), Score("beta-1", 60), Score("bargain-1", 58), Score("claude-opus-5-5", 50)], BenchmarkStore.CacheFile);
        }

        var state = new UiState
        {
            ModelsTab = "Value",
            BenchmarkKey = on ? "test-key" : null,
            BenchmarkCheckedUtc = DateTime.UtcNow   // not due: no download
        };
        var logs = Directory.CreateDirectory(Path.Combine(_home.Root, "logs")).FullName;
        var t = DateTime.UtcNow.ToString("O", System.Globalization.CultureInfo.InvariantCulture);
        File.WriteAllText(Path.Combine(logs, "s.jsonl"), $"{{\"type\":\"assistant\",\"timestamp\":\"{t}\",\"cwd\":\"/w/shop\",\"message\":{{\"id\":\"m1\",\"model\":\"claude-opus-5-5\",\"usage\":{{\"input_tokens\":1500,\"output_tokens\":500}},\"content\":[]}}}}\n");
        var s = new AppState
        {
            State = state,
            Defs = [new AppDefinition { Id = "demo", Name = "Demo App", Logs = { new LogSource { Path = logs, Pattern = "*.jsonl", Format = "claude-session" } } }],
            Apps = [new AppInfo("demo", "Demo App", "agent", null, true, null)]
        };
        s.Settings.BenchmarksEnabled = on;
        var w = new Window
        {
            Width = 1400,
            Height = 900
        };
        ModelsView? view = null;
        var x = new Ctx(s, w, _ => { }, () => { }) { Refresh = () => w.Content = view!.Build(null) };
        view = new ModelsView(x, new ModelEdits(() => ModelCatalog.Rows(_data, File_), (k, v) => ModelCatalog.Save(_data, File_, k, v), (k, f) => ModelCatalog.Reset(File_, k, f)), _ => { });
        w.Content = view.Build(null);
        w.Show();
        Dispatcher.UIThread.RunJobs();
        return w;
    }

    [AvaloniaFact]
    public void The_page_has_a_Value_tab_and_with_benchmarks_off_it_offers_the_switch()
    {
        var w = Open(false);
        Assert.Equal(["Catalog", "Compare", "Value", "Providers"], w.GetVisualDescendants().OfType<TabControl>().Single().Items.OfType<TabItem>().Select(i => i.Header));
        var texts = Ui.Texts(w);
        Assert.Contains("Price against score", texts);
        Assert.Contains(texts, t => t.Contains("Needs benchmark scores", StringComparison.Ordinal));
        Assert.Contains("Turn on in Settings › Benchmarks", texts);
        Assert.Empty(w.GetVisualDescendants().OfType<ValueChart>());
    }

    [AvaloniaFact]
    public void With_scores_the_chart_and_the_side_lists_show_the_model_above_the_line()
    {
        var w = Open(true);
        Ui.WaitUntil(() => w.GetVisualDescendants().OfType<ValueChart>().Any());
        var texts = Ui.Texts(w);
        Assert.Contains("Best value", texts);
        Assert.Contains("bargain-1", texts);   // the only model above the line
        Assert.Contains("Anthropic", texts);
        Assert.Contains("OpenAI", texts);
        Ui.WaitUntil(() => Ui.Texts(w).Contains("Models you used"));   // claude-opus-5-5 is in the made-up log
        Assert.Contains("claude-opus-5-5", Ui.Texts(w));
    }

    [AvaloniaFact]
    public void Price_ticks_are_one_two_five_steps_that_cover_the_range()
    {
        var ticks = ValueChart.Ticks(0.3, 25);
        Assert.Equal(0.2, ticks[0]);
        Assert.Equal(50, ticks[^1]);
        Assert.Contains(1.0, ticks);
        Assert.Contains(10.0, ticks);
        Assert.Equal(ticks.Order(), ticks);
    }

    [AvaloniaFact]
    public void The_tip_names_the_model_its_price_and_where_it_stands()
    {
        var tip = ValueChart.Tip(new("gpt-5-codex", "openai", 4.5, 63, 3.4, true), true);
        Assert.Contains("gpt-5-codex", tip);
        Assert.Contains("$4.50 per 1M tokens · score 63", tip);
        Assert.Contains("Above the line by 3 points", tip);
        Assert.Contains("In your logs", tip);
        Assert.DoesNotContain("the line", ValueChart.Tip(new("a", "x", 1, 40, 0, false), false));
    }
}
