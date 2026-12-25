// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using AiStackprint.Services;
using AiStackprint.Ui;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;

using Xunit;

namespace AiStackprint.App.Tests;

public sealed class AppToolkitCardTests
{
    private static readonly string? _out = Environment.GetEnvironmentVariable("STACKPRINT_SHOTS");

    private static Item I(string app, string kind, string name) => new(kind, name, "", "", "User", "/p/" + name) { App = app };

    private static AppState State(bool withItems)
    {
        var s = new AppState { Apps = [new("claude-code", "Claude Code", "agent", null, true, null), new("codex", "Codex", "agent", null, true, null)] };
        if (withItems)
        {
            s.Items = [I("claude-code", "Skill", "a"), I("claude-code", "Skill", "b"), I("claude-code", "Plugin", "p"), I("codex", "Skill", "c")];
            s.Mcp = [new McpServer("m", "", "f", null, false) { Apps = ["codex"] }];
        }

        return s;
    }

    private static Window Show(Control content)
    {
        var w = new Window { Width = 1300, Height = 900, Content = new ScrollViewer { Content = content } };
        w.Show();
        Dispatcher.UIThread.RunJobs();
        return w;
    }

    [AvaloniaFact]
    public void The_dashboard_has_an_Apps_card_when_there_is_something_to_show_and_none_when_there_is_not()
    {
        var with = Show(DashboardView.Build(new Ctx(State(true), new Window(), _ => { }, () => { })));
        Assert.Single(with.GetVisualDescendants().OfType<FlowChart>());

        var without = Show(DashboardView.Build(new Ctx(State(false), new Window(), _ => { }, () => { })));
        Assert.Empty(without.GetVisualDescendants().OfType<FlowChart>());
    }

    [AvaloniaFact]
    public void A_ribbon_has_its_tip_and_is_found_under_the_pointer()
    {
        var s = State(true);
        var flow = AppToolkit.From(s.Items, s.Mcp, s.Apps);
        var skills = flow.Ribbons.Single(r => r.AppIndex == 0 && r.Kind == "Skill");
        Assert.Equal("Claude Code → Skills: 2", FlowChart.Tip(flow, skills));

        var chart = new FlowChart(flow, _ => { });
        Show(chart);
        Assert.Equal(skills, chart.RibbonAt(chart.Middle(skills)));
        Assert.Null(chart.RibbonAt(new Point(-5, -5)));
    }

    [AvaloniaFact]
    public void The_arrows_walk_the_ribbons_and_Enter_opens_the_one_in_front()
    {
        var s = State(true);
        var flow = AppToolkit.From(s.Items, s.Mcp, s.Apps);
        var opened = new List<ToolkitRibbon>();
        var chart = new FlowChart(flow, opened.Add);
        Show(chart);

        chart.RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = Key.Down });
        chart.RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = Key.Down });
        chart.RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = Key.Enter });

        Assert.Equal([flow.Ribbons[1]], opened);
        Assert.True(chart.Focusable);
    }

    [AvaloniaFact]
    public void Kinds_flow_on_to_their_levels_and_a_click_there_opens_the_kind_at_that_level()
    {
        var s = State(true);
        var flow = AppToolkit.From(s.Items, s.Mcp, s.Apps);
        var opened = new List<ToolkitPlace>();
        var chart = new FlowChart(flow, _ => { }, opened.Add);
        Show(chart);

        var skills = flow.Places.Single(p => p.Kind == "Skill");
        Assert.Equal("Skills → User: 3", FlowChart.Tip(skills));
        chart.Focus(flow.Ribbons.Count + flow.Places.ToList().IndexOf(skills));   // the kind-to-level ribbons come after the app-to-kind ones
        chart.RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = Key.Enter });
        Assert.Equal([skills], opened);
    }

    [Fact]
    public void Apps_sweep_in_one_after_the_other_and_end_complete()
    {
        // 3 apps: the first starts at once, the last when half the time has gone; each takes half the time
        Assert.Equal(0, FlowChart.Sweep(0, 0, 3));
        Assert.True(FlowChart.Sweep(0.25, 0, 3) > 0);
        Assert.Equal(0, FlowChart.Sweep(0.25, 2, 3));
        Assert.True(FlowChart.Sweep(0.5, 0, 3) > FlowChart.Sweep(0.5, 1, 3));
        Assert.Equal(1, FlowChart.Sweep(1, 2, 3));
        Assert.Equal(1, FlowChart.Sweep(0.5, 0, 1));   // one app: it starts at once and is whole at half time
    }

    [AvaloniaFact]
    public void Fades_run_straight_across_over_the_half_next_to_the_kind_so_ribbons_meeting_there_join_smoothly()
    {
        // into a kind at x 400: from the middle to the kind, whatever the slope; out of a kind at x 400: from the kind to the middle
        var (from, to) = FlowChart.FadeSpan(0, 400, 50, false);
        Assert.Equal((new Point(200, 50), new Point(400, 50)), (from, to));
        (from, to) = FlowChart.FadeSpan(400, 800, 90, true);
        Assert.Equal((new Point(600, 90), new Point(400, 90)), (from, to));
    }

    [AvaloniaFact]
    public void A_ribbon_opens_the_list_of_its_kind_for_its_app_and_servers_open_their_page()
    {
        var s = State(true);
        var flow = AppToolkit.From(s.Items, s.Mcp, s.Apps);
        var browsed = new List<(string, string?, string?)>();
        var went = new List<string>();
        var atLevel = new List<(string, string)>();
        var x = new Ctx(s, new Window(), went.Add, () => { }) { Browse = (k, a, q) => browsed.Add((k, a, q)), BrowseLevel = (k, l) => atLevel.Add((k, l)) };

        DashboardView.Open(x, flow, flow.Ribbons.Single(r => r.AppIndex == 0 && r.Kind == "Skill"));
        DashboardView.Open(x, flow, flow.Ribbons.Single(r => r.Kind == "Server"));
        DashboardView.Open(x, "Plugin", "User");   // a kind-to-level ribbon
        DashboardView.Open(x, "Agent", null);      // a kind

        Assert.Equal([("Skill", "claude-code", null), ("Agent", null, null)], browsed);
        Assert.Equal([("Plugin", "User")], atLevel);
        Assert.Equal(["Mcp"], went);
    }

    /// <summary>A machine with eight apps, to see the card in both themes (a screenshot when STACKPRINT_SHOTS is set).</summary>
    [AvaloniaFact]
    public void The_card_in_light_and_dark()
    {
        var counts = new (string Id, string Name, int Plugin, int Skill, int Command, int Agent, int Server)[]
        {
            ("claude-code", "Claude Code", 14, 84, 31, 12, 9), ("codex-cli", "Codex CLI", 3, 41, 0, 0, 6), ("cursor", "Cursor", 5, 12, 8, 0, 7), ("gemini-cli", "Gemini CLI", 2, 9, 4, 0, 3),
            ("copilot", "Copilot", 1, 6, 0, 3, 2), ("opencode", "OpenCode", 0, 5, 2, 1, 2), ("zed", "Zed", 0, 3, 1, 0, 1), ("amp", "Amp", 0, 1, 0, 0, 1),
        };
        var s = new AppState { Apps = [.. counts.Select(c => new AppInfo(c.Id, c.Name, "agent", null, true, null))] };
        foreach (var c in counts)
        {
            s.Items.AddRange(Enumerable.Range(0, c.Plugin).Select(n => I(c.Id, "Plugin", $"{c.Id}-p{n}")));
            s.Items.AddRange(Enumerable.Range(0, c.Skill).Select(n => I(c.Id, "Skill", $"{c.Id}-s{n}")));
            s.Items.AddRange(Enumerable.Range(0, c.Command).Select(n => I(c.Id, "Command", $"{c.Id}-c{n}")));
            s.Items.AddRange(Enumerable.Range(0, c.Agent).Select(n => I(c.Id, "Agent", $"{c.Id}-a{n}")));
            s.Mcp.AddRange(Enumerable.Range(0, c.Server).Select(n => new McpServer($"{c.Id}-m{n}", "", "f", null, false) { Apps = n == 0 ? [c.Id, "codex-cli"] : [c.Id] }));
        }

        try
        {
            Shots(s);
        }
        finally
        {
            Theme.Appearance(Application.Current!, SettingsStore.Defaults());   // the default look again, for the tests after this one
        }
    }

    private static void Shots(AppState s)
    {
        foreach (var theme in new[] { "Light", "Dark" })
        {
            var settings = SettingsStore.Defaults();
            settings.Theme = theme;
            Theme.Appearance(Application.Current!, settings);
            var card = DashboardView.AppToolkits(new Ctx(s, new Window(), _ => { }, () => { }))!;
            var w = Ui.Show(new Border { Child = card, Padding = new Thickness(Space.XXL), Width = 1000, VerticalAlignment = Avalonia.Layout.VerticalAlignment.Top }.Themed(Border.BackgroundProperty, W.Surface));
            using var frame = w.CaptureRenderedFrame();
            Assert.NotNull(frame);
            if (_out != null)
            {
                Directory.CreateDirectory(_out);
#pragma warning disable CS0618 // Save(path) writes a PNG; see ScreenshotTests.Shot
                frame.Save(Path.Combine(_out, $"feature-app-toolkit-{theme.ToLowerInvariant()}.png"));
#pragma warning restore CS0618
            }
        }
    }
}
