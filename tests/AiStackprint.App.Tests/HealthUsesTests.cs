// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Globalization;
using System.Text.Json;

using AiStackprint.Models;
using AiStackprint.Services;
using AiStackprint.Ui;

using Avalonia.Controls;
using Avalonia.Headless.XUnit;

using Xunit;

namespace AiStackprint.App.Tests;

/// <summary>The Health rows from the session logs: they come after the others, and their buttons open the last error and the Hooks page.</summary>
public sealed class HealthUsesTests : IDisposable
{
    private static readonly string? _out = Environment.GetEnvironmentVariable("STACKPRINT_SHOTS");
    private readonly FakeHome _home = new();
    private readonly List<string> _went = [];

    public void Dispose() => _home.Dispose();

    private (Window Window, AppState State, HealthView View) Show()
    {
        var at = 0;
        string Run(string ev, string command, int exitCode, int ms) => JsonSerializer.Serialize(new
        {
            type = "attachment",
            uuid = "h" + at,
            timestamp = DateTime.Today.AddSeconds(++at).ToUniversalTime().ToString("O", CultureInfo.InvariantCulture),
            sessionId = "s",
            cwd = "/work/shop",
            attachment = new { type = exitCode == 0 ? "hook_success" : "hook_non_blocking_error", hookEvent = ev, command, exitCode, stderr = exitCode == 0 ? "" : "Python was not found", durationMs = ms }
        });
        _home.Write(".demo/logs/a.jsonl", string.Join('\n', Enumerable.Range(0, 4).Select(_ => Run("Stop", "python3 trace.py", 49, 300)).Concat(Enumerable.Range(0, 12).Select(_ => Run("PreToolUse", "check.sh", 0, 1900)))) + "\n");
        static Hook HookOf(string ev, string what) => new(ev, null, what, "command", "/u/settings.json") { Apps = ["demo"], Level = "User" };
        var s = new AppState
        {
            Defs = [new AppDefinition { Id = "demo", Name = "Demo App", Logs = { new LogSource { Path = Path.Combine(_home.Root, ".demo", "logs"), Pattern = "*.jsonl", Format = "claude-session" } } }],
            Apps = [new("demo", "Demo App", "agent", null, true, null)],
            Hooks = [HookOf("Stop", "python3 trace.py"), HookOf("PreToolUse", "check.sh")],
            Health = [new HealthIssue("Skills", "review", "demo", new Finding(Phrase.Raw("No description."), true))],
            ProjectHealth = []
        };
        var w = new Window { Width = 1300, Height = 800 };
        var view = new HealthView(new Ctx(s, w, _went.Add, () => { }));
        w.Content = view.Build();
        w.Show();
        return (w, s, view);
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
    public void The_rows_from_the_logs_join_the_others_and_can_be_searched_by_command()
    {
        var (w, _, view) = Show();
        Assert.Contains("No description.", Ui.Texts(w));   // at once
        Ui.WaitUntil(() => Ui.Texts(w).Contains("Failed every time: 4 runs in the last 30 days, the last one today."));
        Ui.WaitUntil(() => !Ui.Texts(w).Contains("Reading the session logs…"));
        Assert.Contains("Slow: 1.9 s on average before each tool call, 23 s in the last 30 days.", Ui.Texts(w));
        Assert.Contains("python3 trace.py", Ui.Texts(w));
        Shot(w, "health-uses");

        view.Leave();
        w.Content = view.Build();
        Ui.WaitUntil(() => Ui.Texts(w).Contains("python3 trace.py"));   // the next visit: from the same read
        w.Close();
    }

    [AvaloniaFact]
    public void The_buttons_open_the_last_error_and_the_hooks_page_on_time()
    {
        var (w, s, _) = Show();
        Ui.WaitUntil(() => Ui.Buttons(w, "Last error").Count == 1);
        Ui.Click(Ui.Button(w, "Last error"));
        Ui.WaitUntil(() => w.OwnedWindows.Any(d => Ui.Texts(d).Contains("Python was not found")));
        w.OwnedWindows[0].Close();

        Ui.Click(Ui.Button(w, "Show time"));
        Assert.Equal(["Hooks"], _went);
        Assert.True(s.State.HookTime);
        Assert.Contains("Hooks", s.State.UseTabs);
        w.Close();
    }
}
