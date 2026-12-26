// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using AiStackprint.Services;
using AiStackprint.Ui;

using Avalonia.Controls;
using Avalonia.Headless.XUnit;

using Xunit;

namespace AiStackprint.App.Tests;

/// <summary>The Provider filter on Usage and Apps: two apps with sessions, one that runs models itself, one with nothing to read.</summary>
public sealed class ProviderFilterTests : IDisposable
{
    private static readonly string? _out = Environment.GetEnvironmentVariable("STACKPRINT_SHOTS");
    private readonly string _tmp = Directory.CreateTempSubdirectory("provider-filter-").FullName;

    public void Dispose() => Directory.Delete(_tmp, true);

    private AppDefinition Def(string id, string name, string model, int input)
    {
        var dir = Directory.CreateDirectory(Path.Combine(_tmp, id)).FullName;
        var t = DateTime.UtcNow.AddMinutes(-5).ToString("yyyy-MM-ddTHH:mm:ssZ");
        File.WriteAllText(Path.Combine(dir, "s.jsonl"), $"{{\"type\":\"assistant\",\"timestamp\":\"{t}\",\"cwd\":\"/w/{id}\",\"message\":{{\"id\":\"{id}\",\"model\":\"{model}\",\"usage\":{{\"input_tokens\":{input},\"output_tokens\":10}},\"content\":[]}}}}\n");
        return new AppDefinition { Id = id, Name = name, Logs = { new LogSource { Path = dir, Pattern = "*.jsonl", Format = "claude-session" } } };
    }

    private (Window W, Ctx X) Open()
    {
        var s = new AppState
        {
            Defs = [Def("one", "First App", "claude-opus-5-5", 1_500_000), Def("two", "Second App", "gpt-5", 700_000), new() { Id = "run", Name = "Runner", RunsModels = true }, new() { Id = "ed", Name = "Some Editor" }],
            Apps = [new("one", "First App", "agent", null, true, null), new("two", "Second App", "agent", null, true, null), new("run", "Runner", "runtime", null, true, null), new("ed", "Some Editor", "editor", null, true, null)]
        };
        var w = new Window { Width = 1280, Height = 900 };
        return (w, new Ctx(s, w, _ => { }, () => { }) { Routes = () => new RouteScan(_tmp, _ => null) });
    }

    private static void Shot(Window w, string name)
    {
        if (_out != null)
        {
            Directory.CreateDirectory(_out);
            Ui.SaveFrame(w, Path.Combine(_out, name + ".png"));
        }
    }

    [AvaloniaFact]
    public void Every_card_on_Usage_follows_the_filter_and_Select_all_brings_the_rest_back()
    {
        var (w, x) = Open();
        w.Content = new UsageView(x).Build();
        w.Show();
        Ui.WaitUntil(() => Ui.Texts(w).Contains("By app"), 15000);
        Assert.Contains("2.2M", Ui.Texts(w));

        var boxes = Ui.FilterBoxes(w, "Provider");
        Assert.Equal(3, boxes.Count);   // Select all, Anthropic, OpenAI
        boxes[2].IsChecked = false;
        Ui.WaitUntil(() => Ui.Texts(w).Contains("1.5M"));
        Assert.False(boxes[0].IsChecked);
        Assert.DoesNotContain("Second App", Ui.Texts(w));
        Assert.Contains(Ui.Texts(w), t => t.StartsWith("Only Anthropic.", StringComparison.Ordinal));
        Shot(w, "provider-filter-usage");

        boxes[0].IsChecked = true;
        Ui.WaitUntil(() => Ui.Texts(w).Contains("Second App"));
        Assert.True(boxes[2].IsChecked);
        w.Close();
    }

    [AvaloniaFact]
    public void Apps_get_a_Provider_column_once_the_logs_are_read_and_can_be_filtered_by_it()
    {
        var (w, x) = Open();
        w.Content = new AppsView(x).Build();
        w.Show();
        Ui.WaitUntil(() => Ui.Texts(w).Contains("OpenAI"), 15000);

        var texts = Ui.Texts(w);
        Assert.Contains("Anthropic", texts);
        Assert.Contains("the app itself", texts);
        Assert.Contains("Not known", texts);
        Shot(w, "provider-filter-apps");

        Ui.FilterOnly(w, "Provider", "OpenAI");
        Ui.WaitUntil(() => !Ui.Texts(w).Contains("First App"));
        Assert.Contains("Second App", Ui.Texts(w));
        w.Close();
    }
}
