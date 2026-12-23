// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Text.Json.Nodes;
using AiStackprint.Models;
using AiStackprint.Services;
using AiStackprint.Ui;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.LogicalTree;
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

    private static Benchmark Score(string slug, double score, double cost) => new(slug, slug, "", score, null, null, null, null, null, null, cost);

    private Window Open(bool on, params Benchmark[] more)
    {
        if (on)
        {
            BenchmarkStore.Save([Score("alpha-1", 40, 1), Score("alpha-2", 50, 3), Score("beta-1", 60, 10), Score("bargain-1", 58, 2), Score("claude-opus-5-5", 50, 4), .. more], BenchmarkStore.CacheFile);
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
        Assert.Contains("Score against cost per task", texts);
        Assert.Contains(texts, t => t.Contains("Needs benchmark scores", StringComparison.Ordinal));
        Assert.Contains("Turn on in Settings › Benchmarks", texts);
        Assert.Empty(w.GetVisualDescendants().OfType<ValueChart>());
    }

    [AvaloniaFact]
    public void With_scores_the_chart_and_the_side_lists_list_the_models_on_the_Pareto_line()
    {
        var w = Open(true);
        Ui.WaitUntil(() => w.GetVisualDescendants().OfType<ValueChart>().Any());
        var texts = Ui.Texts(w);
        Assert.Contains("Best value", texts);
        Assert.Contains("bargain-1", texts);   // on the line
        Assert.Contains("Anthropic", texts);
        Assert.Contains("OpenAI", texts);
        Ui.WaitUntil(() => Ui.Texts(w).Contains("claude-opus-5-5"));   // a row of "Models you used": it is in the made-up logs
        Assert.Contains("claude-opus-5-5", Ui.Texts(w));
    }

    [AvaloniaFact]
    public void Cost_ticks_are_one_two_five_steps_that_cover_the_range()
    {
        var ticks = ValueChart.Ticks(0.3, 25);
        Assert.Equal(0.2, ticks[0]);
        Assert.Equal(50, ticks[^1]);
        Assert.Contains(1.0, ticks);
        Assert.Contains(10.0, ticks);
        Assert.Equal(ticks.Order(), ticks);
    }

    [AvaloniaFact]
    public void The_tip_names_the_run_its_cost_and_where_it_stands()
    {
        var tip = ValueChart.Tip(new("GPT-6 (High)", "GPT-6", "High", "openai", "gpt-6", 4.5, 63, 0, true));
        Assert.Contains("GPT-6 (High)", tip);
        Assert.Contains("$4.50 per task · score 63", tip);
        Assert.Contains("On the Pareto line", tip);
        Assert.Contains("In your logs", tip);
        Assert.Contains("by 3 points", ValueChart.Tip(new("a", "a", "", "x", null, 1, 40, 3, false)));
    }

    [AvaloniaFact]
    public void The_chart_starts_with_the_best_run_of_each_model()
    {
        var w = Open(true);
        Ui.WaitUntil(() => w.GetVisualDescendants().OfType<ValueChart>().Any());
        var chart = w.GetVisualDescendants().OfType<ValueChart>().Single();
        Assert.Equal(5, chart.Picked.Count);
        Assert.Contains("5 of 5 runs", w.GetVisualDescendants().OfType<TextBlock>().Select(t => t.Text));
    }

    [AvaloniaFact]
    public void The_dialog_lists_the_models_and_Best_of_each_goes_back_to_the_default()
    {
        var map = ModelValue.Build([], [Score("GPT-low", 40, 1), Score("GPT-high", 50, 3)], new HashSet<string>());
        var owner = Ui.Show(new Panel());
        var dialog = Dialogs.RunPicker(map, []);
        var result = dialog.ShowDialog<Dialogs.RunPick?>(owner);
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(2, dialog.GetVisualDescendants().OfType<CheckBox>().Count());

        Press(dialog, "Best of each");
        Press(dialog, "Apply");
        Ui.WaitUntil(() => result.IsCompleted);

        Assert.NotNull(result.Result);
        Assert.Null(result.Result.Names);
    }

    [AvaloniaFact]
    public void A_models_box_is_partly_checked_until_it_checks_all_and_its_effort_levels_open_on_a_click()
    {
        var map = ModelValue.Build([], [Score("GPT (Low)", 40, 1), Score("GPT (High)", 50, 3)], new HashSet<string>());
        var dialog = Dialogs.RunPicker(map, map.BestRuns());
        dialog.Show();
        Dispatcher.UIThread.RunJobs();
        List<CheckBox> Boxes() => [.. dialog.GetVisualDescendants().OfType<CheckBox>()];
        Assert.Null(Assert.Single(Boxes()).IsChecked);   // the effort levels are closed

        Ui.ClickText(dialog, "1 of 2");

        Assert.Equal(3, Boxes().Count);

        Ui.Click(Boxes()[0]);
        Dispatcher.UIThread.RunJobs();

        Assert.All(Boxes(), b => Assert.True(b.IsChecked));
        dialog.Close();
    }

    [AvaloniaFact]
    public void A_table_row_of_a_catalog_model_opens_it_in_the_Catalog_every_time()
    {
        var w = Open(true);
        Ui.WaitUntil(() => w.GetVisualDescendants().OfType<ValueChart>().Any());
        TabControl Tabs() => w.GetVisualDescendants().OfType<TabControl>().First();

        for (var time = 0; time < 2; time++)
        {
            Tabs().SelectedIndex = 2;
            Ui.WaitUntil(() => Ui.Texts(w).Contains("Best value"));

            Ui.ClickText(w, "bargain-1");

            Assert.Equal(0, Tabs().SelectedIndex);
            Assert.Contains("bargain-1", w.GetVisualDescendants().OfType<TextBox>().Select(b => b.Text));
        }
    }

    [AvaloniaFact]
    public void The_dialog_keeps_its_place_in_a_long_list_and_a_click_on_a_name_only_checks_it()
    {
        var map = ModelValue.Build([], [.. Enumerable.Range(10, 40).SelectMany(i => new[] { Score($"M{i} (Low)", i, 1), Score($"M{i} (High)", i + 1, 2) })], new HashSet<string>());
        var dialog = Dialogs.RunPicker(map, []);
        dialog.Show();
        Dispatcher.UIThread.RunJobs();

        Ui.ClickText(dialog, "M30");

        Assert.Equal(40, dialog.GetVisualDescendants().OfType<CheckBox>().Count());   // checked, not opened
        var scroll = dialog.GetVisualDescendants().OfType<ScrollViewer>().First(s => s.Extent.Height > s.Viewport.Height);
        var at = scroll.Offset.Y;
        Assert.True(at > 0);

        Ui.ClickText(dialog, "M30");

        Assert.Equal(at, scroll.Offset.Y);
        dialog.Close();
    }

    [AvaloniaFact]
    public void A_table_row_of_a_model_outside_the_catalog_shows_it_on_the_chart()
    {
        var w = Open(true, Score("Elsewhere", 65, 20));
        Ui.WaitUntil(() => w.GetVisualDescendants().OfType<ValueChart>().Any());
        var chart = w.GetVisualDescendants().OfType<ValueChart>().Single();
        chart.Picked = new HashSet<string>();

        Ui.ClickText(w, "Elsewhere");

        Assert.Equal("Elsewhere", chart.JoinedModel);
    }

    [AvaloniaFact]
    public void Apply_without_a_change_keeps_the_default_and_dropped_runs_are_left_out()
    {
        var map = ModelValue.Build([], [Score("GPT-low", 40, 1), Score("GPT-high", 50, 3)], new HashSet<string>());
        var owner = Ui.Show(new Panel());
        var dialog = Dialogs.RunPicker(map, [.. map.BestRuns(), "gone"]);
        var result = dialog.ShowDialog<Dialogs.RunPick?>(owner);
        Dispatcher.UIThread.RunJobs();
        Assert.Contains($"{map.BestRuns().Count} of {map.Points.Count} runs", Ui.Texts(dialog));

        Press(dialog, "Apply");
        Ui.WaitUntil(() => result.IsCompleted);

        Assert.NotNull(result.Result);
        Assert.Null(result.Result.Names);
    }

    [AvaloniaTheory]
    [InlineData(0, 0, 10, 10, true)]     // the line runs through it
    [InlineData(6, 0, 3, 3, false)]      // above the line
    [InlineData(12, 12, 5, 5, false)]    // past its end
    public void A_name_box_knows_whether_the_line_crosses_it(double x, double y, double width, double height, bool crosses) =>
        Assert.Equal(crosses, ValueChart.Crosses([new Point(0, 0), new Point(10, 10)], new Rect(x, y, width, height)));

    private static void Press(Window w, string label) =>
        Ui.Click(w.GetVisualDescendants().OfType<Button>().First(b => b.Content as string == label || Ui.Texts(b).Contains(label)));

    [AvaloniaFact]
    public void Each_quarter_of_the_chart_has_its_own_label()
    {
        Assert.Equal(4, ValueChart.QuarterNames.Select(q => (q.Right, q.Low)).Distinct().Count());
        Assert.All(ValueChart.QuarterNames, q => Assert.Equal($"{(q.Low ? "Low" : "High")} score, {(q.Right ? "high" : "low")} cost", q.Name));
    }
}
