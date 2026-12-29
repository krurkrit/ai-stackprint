// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using AiStackprint.Services;
using AiStackprint.Ui;

using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Styling;

using Xunit;

namespace AiStackprint.App.Tests;

/// <summary>Test on the Servers page: the question before it, the row while it runs and after, and what it found. No server is started here.</summary>
public sealed class ServerTestViewTests : IDisposable
{
    private static readonly string? _out = Environment.GetEnvironmentVariable("STACKPRINT_SHOTS");
    private readonly FakeHome _home = new();
    private readonly List<string> _ran = [];
    private Ctx _x = null!;

    public void Dispose() => _home.Dispose();

    private Window Show(Func<ServerDefinition, CancellationToken, Task<ServerTestResult>>? run = null)
    {
        _home.Write(".demo/mcp.json", """
            {
              "mcpServers": {
                "browser": { "command": "npx", "args": ["-y", "browser-tools"], "env": { "BROWSER_KEY": "plain-value-1" } },
                "figma": { "url": "https://mcp.test/mcp", "headers": { "X-Team": "red-team-7" } },
                "needs": { "command": "run", "env": { "K": "${AISP_NOT_SET}" } }
              }
            }
            """);
        var file = Path.Combine(_home.Root, ".demo", "mcp.json");
        var s = new AppState
        {
            Defs = [new AppDefinition { Id = "demo", Name = "Demo App" }],
            Apps = [new("demo", "Demo App", "agent", null, true, null)],
            Mcp = [.. McpServers.InFile(file).Select(m => m with { Apps = ["demo"] }), new McpServer("csharp", "csharp-ls", file, null, false) { Apps = ["demo"], Kind = "LSP" }]
        };
        var w = new Window { Width = 1400, Height = 520 };
        _x = new Ctx(s, w, _ => { }, () => { });
        _x.Tests.Run = (d, ct) =>
        {
            _ran.Add(d.Address?.Host ?? string.Join(' ', d.Command));
            return run!(d, ct);
        };
        w.Content = new McpView(_x).Build();
        w.Show();
        Ui.WaitUntil(() => Tests(w) == 3);   // none for the language server
        return w;
    }

    /// <summary>The rows that offer Test (the column's head says it too).</summary>
    private static int Tests(Window w) => Ui.Texts(w).Count(t => t == "Test") - 1;

    private static Button Named(Window w, string name) =>
        Avalonia.VisualTree.VisualExtensions.GetVisualDescendants(w).OfType<Button>().Single(b => ToolTip.GetTip(b) as string == name);

    private static bool HasStop(Window w) => Avalonia.VisualTree.VisualExtensions.GetVisualDescendants(w).OfType<Button>().Any(b => ToolTip.GetTip(b) as string == "Stop");

    /// <summary>Test on a row (browser, figma, needs), and the window it opens.</summary>
    private static Window Ask(Window w, int row)
    {
        Ui.ClickText(w, "Test", row + 1);
        Ui.WaitUntil(() => w.OwnedWindows.Count == 1);
        return w.OwnedWindows[0];
    }

    private static void Shot(Window w, string name)
    {
        if (_out != null)
        {
            Directory.CreateDirectory(_out);
            foreach (var theme in new[] { ThemeVariant.Light, ThemeVariant.Dark })
            {
                w.RequestedThemeVariant = theme;
                Ui.SaveFrame(w, Path.Combine(_out, $"{name}-{theme}.png"));
            }
        }
    }

    [AvaloniaFact]
    public void A_server_that_works_shows_its_time_and_tools()
    {
        var w = Show((_, _) => Task.FromResult(new ServerTestResult(ServerTestResult.Outcome.Works, 1200, null) { Tools = [new("create_issue", "Create a new issue"), new("search_code", "")], Tokens = 3200 }));
        var ask = Ask(w, 0);
        var texts = Ui.Texts(ask);
        Shot(ask, "server-test-ask");
        Assert.Contains("npx -y browser-tools", texts);
        Assert.Contains("This package has no fixed version, so starting it can download and run a newer release.", texts);
        Assert.Contains("It gets the environment values from its settings file: BROWSER_KEY.", texts);
        Assert.DoesNotContain(texts, t => t.Contains("plain-value-1", StringComparison.Ordinal));
        Assert.Empty(_ran);

        Ui.Click(Ui.Button(ask, "Start and test"));
        Ui.WaitUntil(() => Ui.Texts(w).Contains("2 tools"));
        Assert.Equal(["npx -y browser-tools"], _ran);
        Shot(w, "server-test-list");

        Ui.ClickText(w, "2 tools");
        Ui.WaitUntil(() => w.OwnedWindows.Count == 1);
        Shot(w.OwnedWindows[0], "server-test-works");
        var found = Ui.Texts(w.OwnedWindows[0]);
        Assert.Contains("browser works", found);
        Assert.Contains("~3,200", found);
        Assert.Contains("create_issue", found);
        w.OwnedWindows[0].Close();
        w.Close();
    }

    [AvaloniaFact]
    public void An_address_is_asked_about_too_and_cancel_does_nothing()
    {
        var w = Show();
        var ask = Ask(w, 1);
        Shot(ask, "server-test-connect");
        var texts = Ui.Texts(ask);
        Assert.Contains("https://mcp.test/mcp", texts);
        Assert.Contains("It sends the headers from the settings file: X-Team.", texts);
        Ui.Click(Ui.Button(ask, "Cancel"));
        Ui.WaitUntil(() => w.OwnedWindows.Count == 0);

        Assert.Empty(_ran);
        Assert.False(HasStop(w));
        Assert.Equal(3, Tests(w));
        w.Close();
    }

    [AvaloniaFact]
    public void Stop_ends_a_running_test_and_a_failed_one_can_be_tested_again()
    {
        var first = true;
        var w = Show(async (_, ct) =>
        {
            if (first)
            {
                first = false;
                await Task.Delay(Timeout.Infinite, ct);
            }

            return new(ServerTestResult.Outcome.NotStarted, 400, Phrase.Of("serverTest.ended", ("time", UseTime.Text(400)), ("code", 1))) { Output = "the daemon is not running" };
        });
        Ui.Click(Ui.Button(Ask(w, 0), "Start and test"));
        Ui.WaitUntil(() => HasStop(w));
        var stop = Named(w, "Stop");
        Ui.WaitUntil(() => Ui.Texts(w).Contains("1 s"));
        Shot(w, "server-test-running");
        Thread.Sleep(2100);
        _x.Tests.Refresh();
        Assert.Contains("2 s", Ui.Texts(w));
        Assert.Same(stop, Named(w, "Stop"));   // a second passing does not replace the button under the pointer
        Ui.Click(stop);
        Ui.WaitUntil(() => Tests(w) == 3);
        Assert.DoesNotContain("Did not start", Ui.Texts(w));

        Ui.Click(Ui.Button(Ask(w, 0), "Start and test"));
        Ui.WaitUntil(() => Ui.Texts(w).Contains("Did not start"));
        Shot(w, "server-test-list-failed");
        Ui.ClickText(w, "Did not start");
        Ui.WaitUntil(() => w.OwnedWindows.Count == 1);
        Shot(w.OwnedWindows[0], "server-test-failed");
        Assert.Contains("the daemon is not running", Ui.Texts(w.OwnedWindows[0]));
        Assert.Contains("The program ended after 400 ms with code 1, before it answered.", Ui.Texts(w.OwnedWindows[0]));
        Ui.Click(Ui.Button(w.OwnedWindows[0], "Test again"));
        Ui.WaitUntil(() => w.OwnedWindows.Count == 1 && Ui.Texts(w.OwnedWindows[0]).Contains("Start this server?"));   // it asks every time
        w.OwnedWindows[0].Close();
        Ui.WaitUntil(() => w.OwnedWindows.Count == 0);
        Ui.Click(Named(w, "Test again"));   // on the row
        Ui.WaitUntil(() => w.OwnedWindows.Count == 1 && Ui.Texts(w.OwnedWindows[0]).Contains("Start this server?"));
        w.OwnedWindows[0].Close();
        w.Close();
    }

    [AvaloniaFact]
    public void A_variable_that_is_not_set_is_the_result_without_a_question()
    {
        var w = Show();
        Ui.ClickText(w, "Test", 3);
        Ui.WaitUntil(() => Ui.Texts(w).Contains("Did not start"));

        Assert.Empty(w.OwnedWindows);
        Assert.Empty(_ran);
        Assert.Contains("AISP_NOT_SET", _x.Tests.Result(_x.S.Mcp[2])!.Text!.English, StringComparison.Ordinal);
        w.Close();
    }
}
