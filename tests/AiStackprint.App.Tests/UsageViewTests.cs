// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using AiStackprint.Ui;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;

using Xunit;

namespace AiStackprint.App.Tests;

public sealed class UsageViewTests : IDisposable
{
    private readonly string _tmp = Directory.CreateTempSubdirectory("aiusageui-").FullName;
    public void Dispose() => Directory.Delete(_tmp, true);

    [AvaloniaFact]
    public void The_page_shows_totals_and_a_row_per_app_with_usage()
    {
        var t = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ");
        File.WriteAllText(Path.Combine(_tmp, "s.jsonl"), $"{{\"type\":\"assistant\",\"timestamp\":\"{t}\",\"cwd\":\"/w/p\",\"message\":{{\"id\":\"m1\",\"model\":\"x-model\",\"usage\":{{\"input_tokens\":1500,\"output_tokens\":500}},\"content\":[]}}}}\n");
        var def = new AppDefinition
        {
            Id = "demo",
            Name = "Demo App",
            Logs = { new LogSource
            {
                Path = _tmp,
                Pattern = "*.jsonl",
                Format = "claude-session"
            } }
        };
        var s = new AppState
        {
            Defs = [def],
            Apps = [new AppInfo("demo", "Demo App", "agent", null, true, null)]
        };
        var w = new Window
        {
            Width = 1200,
            Height = 900
        };
        string? went = null;
        var x = new Ctx(s, w, v => went = v, () => { });
        var view = new UsageView(x);
        w.Content = view.Build();
        w.Show();
        Ui.WaitUntil(() => Ui.Texts(w).Contains("By app"));
        var texts = Ui.Texts(w);
        Assert.Contains("Demo App", texts);
        Assert.Contains("1.5K", texts);   // input tile
        Assert.Contains("Sessions", texts);
        Assert.Contains("By model", texts);
        Assert.Contains("x-model", texts);
        Assert.Contains("When you work", texts);   // the hour-of-day lines, one panel per weekday
        Assert.DoesNotContain("No hourly use yet in this period.", texts);
        Assert.Equal(7, w.GetVisualDescendants().OfType<StackPanel>().Count(p => ToolTip.GetTip(p) is string tip && (tip.Contains("tokens on an average day", StringComparison.Ordinal) || tip.EndsWith(": no use", StringComparison.Ordinal))));

        // An app's row opens its page as Usage › Demo App, not Apps › Demo App
        Ui.ClickText(w, "Demo App", Ui.Texts(w).Count(t => t == "Demo App") - 1);   // the table row, after the chart legend
        Assert.Equal("Usage:demo", went);
        w.Content = new AppDetailView(x).Build("demo", "Usage");
        Dispatcher.UIThread.RunJobs();
        var title = Ui.Texts(w);
        Assert.Equal(["Usage", "›", "Demo App"], title.SkipWhile(t => t != "Usage").Take(3));
        Assert.DoesNotContain("Apps", title);
        Assert.DoesNotContain("Instructions & settings", title);   // usage only: the files, plugins and skills are on the app page
        Assert.DoesNotContain(title, t => t.StartsWith("Plugins", StringComparison.Ordinal));
        Assert.Contains("App page", Ui.ButtonTexts(w));

        // The app page shows no usage: that is on the Usage page
        w.Content = new AppDetailView(x).Build("demo");
        Dispatcher.UIThread.RunJobs();
        Assert.Contains("Instructions & settings", Ui.Texts(w));
        Assert.DoesNotContain("Tokens, cost and days from this app's logs", Ui.Texts(w));
        Assert.DoesNotContain("Open usage", Ui.ButtonTexts(w));
    }

    [AvaloniaFact]
    public void A_heatmap_cell_lists_that_days_sessions_and_a_row_opens_the_session()
    {
        var t = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ");
        var file = Path.Combine(_tmp, "s.jsonl");
        File.WriteAllText(file, $"{{\"type\":\"assistant\",\"timestamp\":\"{t}\",\"cwd\":\"/w/shop\",\"message\":{{\"id\":\"m1\",\"model\":\"claude-opus-5-5\",\"usage\":{{\"input_tokens\":1500,\"output_tokens\":500}},\"content\":[]}}}}\n");
        var def = new AppDefinition { Id = "demo", Name = "Demo App", Logs = { new LogSource { Path = _tmp, Pattern = "*.jsonl", Format = "claude-session" } } };
        var s = new AppState { Defs = [def], Apps = [new AppInfo("demo", "Demo App", "agent", null, true, null)] };
        var w = new Window { Width = 1200, Height = 1500 };
        (string App, string Path)? opened = null;
        UsageView? view = null;
        var x = new Ctx(s, w, _ => { }, () => { }) { OpenSession = (a, p) => opened = (a, p), Refresh = () => w.Content = view!.Build() };
        view = new UsageView(x);
        w.Content = view.Build();
        w.Show();
        Ui.WaitUntil(() => Ui.Texts(w).Contains("Where it went"));

        Assert.DoesNotContain("Started", Ui.Texts(w));   // no cell chosen yet: no list
        var cell = w.GetVisualDescendants().OfType<Border>().First(b => Avalonia.Automation.AutomationProperties.GetName(b) is { } n && n.StartsWith("shop, ", StringComparison.Ordinal) && !n.EndsWith("no use", StringComparison.Ordinal));
        var at = cell.TranslatePoint(new Point(2, 2), w)!.Value;
        Avalonia.Headless.HeadlessWindowExtensions.MouseDown(w, at, Avalonia.Input.MouseButton.Left);
        Avalonia.Headless.HeadlessWindowExtensions.MouseUp(w, at, Avalonia.Input.MouseButton.Left);
        Dispatcher.UIThread.RunJobs();

        Assert.Contains("Started", Ui.Texts(w));
        Ui.ClickText(w, "Demo App", Ui.Texts(w).Count(x => x == "Demo App") - 1 - 1);   // the session's row: after the legend, before the By app row
        Assert.Equal(("demo", file), opened);
        w.Close();
    }

    [AvaloniaFact]
    public void A_day_the_logs_lost_comes_from_the_archive_and_is_marked()
    {
        var t = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ");
        File.WriteAllText(Path.Combine(_tmp, "s.jsonl"), $"{{\"type\":\"assistant\",\"timestamp\":\"{t}\",\"cwd\":\"/w/p\",\"message\":{{\"id\":\"m1\",\"model\":\"x-model\",\"usage\":{{\"input_tokens\":1500,\"output_tokens\":500}},\"content\":[]}}}}\n");
        var def = new AppDefinition { Id = "demo", Name = "Demo App", Logs = { new LogSource { Path = _tmp, Pattern = "*.jsonl", Format = "claude-session" } } };
        var kept = DateOnly.FromDateTime(DateTime.Today.AddDays(-5));
        var archive = new Services.UsageArchive(Path.Combine(_tmp, "archive"), () => 90);
        archive.Save("demo", new Services.UsageResult([new(kept, "x-model", "p", 700, 300, 0, 0, 0, 4, 0)], 1, 1, false));   // a day the tool deleted
        var s = new AppState { Defs = [def], Apps = [new AppInfo("demo", "Demo App", "agent", null, true, null)] };
        var w = new Window { Width = 1200, Height = 900 };
        var x = new Ctx(s, w, _ => { }, () => { }) { Archive = archive };
        w.Content = new UsageView(x).Build();
        w.Show();
        Ui.WaitUntil(() => Ui.Texts(w).Contains("By app"));

        Assert.Contains(DayBars.KeptNote, Ui.Texts(w));
        Assert.Contains(w.GetVisualDescendants().OfType<Grid>(), g => ToolTip.GetTip(g) is string tip && tip.StartsWith(kept.ToString("yyyy-MM-dd"), StringComparison.Ordinal) && tip.Contains(DayBars.KeptTip, StringComparison.Ordinal));
        Assert.Contains("Demo App", Ui.Texts(w));
        w.Close();
    }

    [AvaloniaFact]
    public void An_app_with_no_token_counts_shows_its_limit_readings_by_day_on_Usage_and_on_its_page()
    {
        var cursor = new AppDefinition { Id = "cursor", Name = "Cursor", Limits = "cursor" };
        var s = new AppState { Defs = [cursor], Apps = [new AppInfo("cursor", "Cursor", "editor", null, true, null)] };
        var history = new Services.LimitHistory(Path.Combine(_tmp, "limits"));
        var now = DateTime.Now;
        var yesterday = DateTime.Today.AddDays(-1).AddHours(12);
        history.Add("cursor", [new(yesterday, [new("Requests", 20, null)]), new(yesterday.AddHours(3), [new("Requests", 35, null), new("Premium", 60, null)])], now);
        var w = new Window { Width = 1200, Height = 900 };
        var x = new Ctx(s, w, _ => { }, () => { }) { Limits = new Services.LimitsService(() => s.Settings, history) };
        w.Content = new UsageView(x).Build();
        w.Show();
        Ui.WaitUntil(() => Ui.Texts(w).Contains(ReadingsCard.Tag));

        var texts = Ui.Texts(w);
        Assert.Contains("Cursor", texts);
        Assert.Contains("Highest percent of its limits seen each day · 2 readings kept", texts);
        Assert.Contains("100%", texts);   // a percent axis
        Assert.Contains(w.GetVisualDescendants().OfType<Grid>(), g => ToolTip.GetTip(g) is string tip && tip.StartsWith(yesterday.ToString("yyyy-MM-dd"), StringComparison.Ordinal)
            && tip.Contains("Premium: 60 %", StringComparison.Ordinal) && tip.Contains("Requests: 35 %", StringComparison.Ordinal));
        Assert.Contains(w.GetVisualDescendants().OfType<Grid>(), g => ToolTip.GetTip(g) is string tip && tip.EndsWith("No reading", StringComparison.Ordinal));

        w.Content = new AppDetailView(x).Build("cursor", "Usage");
        Ui.WaitUntil(() => Ui.Texts(w).Contains(ReadingsCard.Tag));
        Assert.Contains("90 days", Ui.Texts(w));   // its own period switch
        w.Close();
    }
}
