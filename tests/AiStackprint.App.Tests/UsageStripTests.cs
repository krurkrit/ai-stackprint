// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using AiStackprint.Services;
using AiStackprint.Ui;

using Avalonia.Controls;
using Avalonia.Headless.XUnit;

using Xunit;

namespace AiStackprint.App.Tests;

public sealed class UsageStripTests
{
    [AvaloniaFact]
    public void With_no_use_the_number_cells_become_one_line_that_says_what_would_fill_them()
    {
        var w = new Window { Width = 1300, Height = 900, Content = LimitsView.Strip(new Ctx(new AppState(), new Window(), _ => { }, () => { })) };
        w.Show();
        Ui.WaitUntil(() => Ui.Texts(w).Any(t => t.StartsWith("No use in the last 30 days.", StringComparison.Ordinal)));

        Assert.DoesNotContain("Today", Ui.Texts(w));
        Assert.DoesNotContain("Top model, 30 days", Ui.Texts(w));
    }

    [AvaloniaFact]
    public void With_use_the_number_cells_show()
    {
        using var home = new FakeHome();
        var at = DateTime.UtcNow.AddMinutes(-5).ToString("O", System.Globalization.CultureInfo.InvariantCulture);
        home.Write("logs/s.jsonl", """{"type":"assistant","timestamp":"AT","message":{"id":"m","role":"assistant","model":"claude-opus-5-5","content":[],"usage":{"input_tokens":100,"output_tokens":20}}}""".Replace("AT", at, StringComparison.Ordinal));
        var def = new AppDefinition { Id = "demo", Name = "Demo", Logs = [new() { Path = "~/logs", Pattern = "*.jsonl", Format = "claude-session" }] };
        var state = new AppState { Defs = [def], Apps = [new AppInfo("demo", "Demo", "agent", "", true, null)] };
        var w = new Window { Width = 1300, Height = 900, Content = LimitsView.Strip(new Ctx(state, new Window(), _ => { }, () => { })) };
        w.Show();
        Ui.WaitUntil(() => Ui.Texts(w).Contains("estimated cost"));

        Assert.Contains("Today", Ui.Texts(w));
        Assert.Contains("Last 7 days", Ui.Texts(w));
        Assert.DoesNotContain(Ui.Texts(w), t => t.StartsWith("No use", StringComparison.Ordinal));
    }
}
