// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using AiStackprint.Services;
using AiStackprint.Ui;

using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;

using Xunit;

namespace AiStackprint.App.Tests;

/// <summary>Settings › Network: its switches change the settings, ask first where the other pages do, and Turn all off stops everything.</summary>
[Collection("Environment")]
public sealed class NetworkSectionTests
{
    private static readonly string? _out = Environment.GetEnvironmentVariable("STACKPRINT_SHOTS");

    private static (Window W, AppState S) Open(double width = 1280)
    {
        var s = new AppState
        {
            Defs =
            [
                new() { Id = "claude-code", Name = "Claude Code", Limits = "claude" }, new() { Id = "codex-cli", Name = "Codex CLI", Limits = "codex", Update = new() { Npm = "@openai/codex" } },
                new() { Id = "gemini-cli", Name = "Gemini CLI", Limits = "gemini" }, new() { Id = "cursor", Name = "Cursor", Limits = "cursor" }
            ],
            Apps = [new("claude-code", "Claude Code", "agent", null, true, null), new("codex-cli", "Codex CLI", "agent", null, true, null), new("gemini-cli", "Gemini CLI", "agent", null, true, null)]
        };
        s.Settings.LimitsEnabled = ["claude-code"];
        s.Settings.CheckStatus = true;
        s.Settings.UpdateHosts = [UpdateSources.Consent(GitSkillUpdates.ApiHost)];   // allowed once, while the daily check is off
        s.State.UpdateCheckedUtc = DateTime.UtcNow.AddHours(-2);
        var w = new Window { Width = width, Height = 1250 };
        var limits = new LimitsService(() => s.Settings);
        limits.Seed("claude-code", new(LimitState.Ok, new("Max", [], DateTime.Now.AddMinutes(-3)), null, null, false));
        Ctx x = null!;
        x = new Ctx(s, w, _ => { }, () => { }) { Limits = limits, Refresh = () => w.Content = new ScrollViewer { Content = NetworkSection.Build(x) } };
        x.Refresh();
        w.Show();
        Dispatcher.UIThread.RunJobs();
        return (w, s);
    }

    private static ToggleSwitch Switch(Window w, string name) => w.GetVisualDescendants().OfType<ToggleSwitch>().Single(t => AutomationProperties.GetName(t) == name);

    private static void Flip(Window w, string name, bool on)
    {
        Switch(w, name).IsChecked = on;
        Dispatcher.UIThread.RunJobs();
    }

    private static void Answer(Window w, string button)
    {
        Ui.Click(Ui.Button(Assert.Single(w.OwnedWindows), button));
        Ui.WaitUntil(() => w.OwnedWindows.Count == 0);
        Dispatcher.UIThread.RunJobs();
    }

    [AvaloniaFact]
    public void It_lists_hosts_what_is_sent_and_when()
    {
        using var home = new FakeHome();
        var (w, _) = Open();
        var texts = Ui.Texts(w);

        Assert.Contains("2 of 10 are on.", texts);
        Assert.Contains("api.anthropic.com", texts.Select(t => t.Replace("\u200B", "", StringComparison.Ordinal)));
        Assert.Contains("Its saved sign-in and project id", texts);
        Assert.Contains("3 min ago", texts);
        Assert.Contains("2 h ago", texts);
        Assert.Contains("Not found here, or hidden: Cursor (cursor.com).", texts);
        if (_out != null)
        {
            Directory.CreateDirectory(_out);
            Ui.SaveFrame(w, Path.Combine(_out, "network.png"));
        }

        w.Close();
    }

    /// <summary>The narrowest window is 900 px with the side menu open: about 620 are left for the card.</summary>
    [AvaloniaFact]
    public void In_the_narrowest_window_nothing_is_cut_off()
    {
        using var home = new FakeHome();
        var (w, _) = Open(620);

        foreach (var b in w.GetVisualDescendants().OfType<Button>().Where(b => ToolTip.GetTip(b) is "Show the names").Concat<Control>(w.GetVisualDescendants().OfType<ToggleSwitch>()))
        {
            var cell = (Control)b.GetVisualParent()!;
            Assert.True(b.Bounds.Width > 0 && b.Bounds.Right <= cell.Bounds.Width + 1, $"{b.GetType().Name}: {b.Bounds} in {cell.Bounds}");
        }

        var cut = w.GetVisualDescendants().OfType<TextBlock>().Where(t => t.IsEffectivelyVisible && t.TextLayout.Width > t.Bounds.Width + 1).Select(t => $"{t.Text}: {t.TextLayout.Width:0} in {t.Bounds.Width:0}");
        if (_out != null)
        {
            Ui.SaveFrame(w, Path.Combine(_out, "network-narrow.png"));
        }

        Assert.Empty(cut);
        w.Close();
    }

    [AvaloniaFact]
    public void Limits_ask_first_and_Cancel_leaves_them_off()
    {
        using var home = new FakeHome();
        var (w, s) = Open();

        Flip(w, "Codex CLI", true);
        Answer(w, "Cancel");
        Assert.Equal(["claude-code"], s.Settings.LimitsEnabled);
        Assert.False(Switch(w, "Codex CLI").IsChecked);

        Flip(w, "Claude Code", false);
        Assert.Empty(s.Settings.LimitsEnabled);
        w.Close();
    }

    [AvaloniaFact]
    public void Allowing_one_host_does_not_turn_on_another_allowed_before()
    {
        using var home = new FakeHome();
        var sources = UpdateSources.All;
        var (w, s) = Open();
        s.Updates = new(DateTime.UtcNow, []);
        var http = UpdateChecker.Http;
        UpdateChecker.Http = new HttpClient(new FakeNetwork(_ => FakeNetwork.Reply(System.Net.HttpStatusCode.ServiceUnavailable)));
        try
        {
            Flip(w, "Newer versions of apps", true);
            Assert.Contains(Ui.Texts(w.OwnedWindows[0]), t => t.Contains("@openai/codex", StringComparison.Ordinal));
            Answer(w, "Allow");
            Ui.WaitUntil(() => !s.CheckingUpdates);

            Assert.True(s.Settings.CheckItemUpdates);
            Assert.Equal([NpmUpdates.RegistryHost], s.Settings.UpdateHosts);
            Assert.False(Switch(w, "Newer versions of skills").IsChecked);
        }
        finally
        {
            UpdateChecker.Http = http;
            Assert.Same(sources, UpdateSources.All);
        }

        w.Close();
    }

    [AvaloniaFact]
    public void Turn_all_off_asks_and_then_leaves_nothing_on()
    {
        using var home = new FakeHome();
        var (w, s) = Open();

        Ui.Click(Ui.Button(w, "Turn all off"));
        Answer(w, "Turn all off");

        Assert.Contains("0 of 10 are on.", Ui.Texts(w));
        Assert.False(s.Settings.CheckStatus);
        Assert.Empty(s.Settings.UpdateHosts);
        Assert.False(Ui.Button(w, "Turn all off").IsEnabled);
        w.Close();
    }
}
