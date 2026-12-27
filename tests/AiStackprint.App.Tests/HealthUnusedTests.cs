// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Globalization;
using System.Text.Json;

using AiStackprint.Models;
using AiStackprint.Services;
using AiStackprint.Ui;

using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;

using Xunit;

namespace AiStackprint.App.Tests;

/// <summary>Review… on Health's rows of unused servers and plugins: what it lists, shows and runs.</summary>
public sealed class HealthUnusedTests : IDisposable
{
    private static readonly string? _out = Environment.GetEnvironmentVariable("STACKPRINT_SHOTS");
    private readonly FakeHome _home = new();
    private readonly List<string> _went = [], _ran = [];
    private int _rescans;

    public void Dispose() => _home.Dispose();

    private string Servers => Path.Combine(_home.Root, ".demo", "mcp.json");

    private (Window Window, HealthView View) Show(bool command, int code = 0)
    {
        foreach (var ago in new[] { 95, 0 })   // the oldest log left says from when every day is counted
        {
            var log = $"{ago}.jsonl";
            _home.Write(".demo/logs/" + log, JsonSerializer.Serialize(new
            {
                type = "user",
                timestamp = DateTime.Today.AddDays(-ago).AddSeconds(1).ToUniversalTime().ToString("O", CultureInfo.InvariantCulture),
                cwd = "/work/shop",
                message = new { role = "user", content = "hi" }
            }) + "\n");
            File.SetLastWriteTime(Path.Combine(_home.Root, ".demo", "logs", log), DateTime.Today.AddDays(-ago).AddSeconds(2));
        }

        _home.Write(".demo/mcp.json", """
            {
              "mcpServers": {
                "github": { "command": "github-mcp" },
                "postgres": { "command": "docker", "args": ["run", "mcp/postgres:1.2"] },
                "figma": { "url": "https://mcp.figma.com/mcp" }
              }
            }
            """);
        _home.Write(".demo/plugins/kit/plugin.json", "{}");
        var kit = Path.Combine(_home.Root, ".demo", "plugins", "kit");
        Directory.SetCreationTime(kit, DateTime.Today.AddDays(-60));
        var plugin = new Item("Plugin", "kit@market", "", "", "User", kit) { App = "demo", Provides = ["skills", "mcp"] };
        var s = new AppState
        {
            Defs =
            [
                new AppDefinition
                {
                    Id = "demo", Name = "Demo App", Logs = { new LogSource { Path = Path.Combine(_home.Root, ".demo", "logs"), Pattern = "*.jsonl", Format = "claude-session" } },
                    PluginCommands = new() { Remove = ["demo", "plugin", "uninstall", "{plugin}"] },
                    ServerCommands = command ? new() { File = Servers, Remove = ["demo", "mcp", "remove", "{server}"] } : null
                }
            ],
            Apps = [new("demo", "Demo App", "agent", null, true, null)],
            Items = [plugin, new Item("Skill", "draw", "", "", "User", _home.Root) { App = "demo", Plugin = "kit@market" }],
            Mcp = [.. McpServers.InFile(Servers).Select(m => m with { Apps = ["demo"] }), new McpServer("board", "board.exe", kit, null, false) { Apps = ["demo"], Plugin = "kit@market" }],
            Health = [],
            ProjectHealth = []
        };
        var w = new Window { Width = 1300, Height = 900 };
        var view = new HealthView(new Ctx(s, w, _went.Add, () => _rescans++) { Open = i => _went.Add("open " + i.Name) })
        {
            RunCommand = (c, _) =>
            {
                _ran.Add(string.Join(' ', c));
                if (code == 0 && c[1] == "mcp")
                {
                    File.WriteAllLines(Servers, File.ReadLines(Servers).Where(l => !l.Contains($"\"{c[^1]}\"", StringComparison.Ordinal)).ToList());
                }

                return Task.FromResult((code, Phrase.Raw(code == 0 ? "" : "No such server")));
            }
        };
        w.Content = view.Build();
        w.Show();
        Ui.WaitUntil(() => Ui.Buttons(w, "Review…").Count == 2);
        return (w, view);
    }

    private static Window Review(Window w, bool plugins = false)
    {
        var place = Ui.Texts(w).ToList();
        var serversFirst = place.IndexOf("4 servers") < place.IndexOf("1 plugin");
        Ui.Click(Ui.Buttons(w, "Review…")[plugins == serversFirst ? 1 : 0]);
        Ui.WaitUntil(() => w.OwnedWindows.Count == 1);
        return w.OwnedWindows[0];
    }

    private static void Tick(Window d, params int[] at)
    {
        var boxes = d.GetVisualDescendants().OfType<CheckBox>().ToList();
        foreach (var i in at)
        {
            boxes[i].IsChecked = true;
        }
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
    public void Ticked_servers_go_with_the_apps_own_command()
    {
        var (w, _) = Show(command: true);
        Shot(w, "unused-health");
        var d = Review(w);
        Assert.False(Ui.Button(d, "Remove").IsEnabled);
        Assert.Contains("From the plugin kit@market", Ui.Texts(d));
        Tick(d, 0, 1);
        Ui.WaitUntil(() => Ui.Buttons(d, "Remove 2 servers").Count == 1);
        Ui.WaitUntil(() => Ui.Texts(d).Contains("demo mcp remove github\ndemo mcp remove postgres"));
        Shot(d, "unused-servers");
        Assert.Empty(_ran);
        Ui.Click(Ui.Button(d, "Remove 2 servers"));
        Ui.WaitUntil(() => _rescans == 1);
        Assert.Equal(["demo mcp remove github", "demo mcp remove postgres"], _ran);
        Assert.Equal(["figma"], McpServers.InFile(Servers).Select(s => s.Name));
        Assert.Equal(2, ChangeBackups.List(DataFolder.Backups).Count(r => r.Kind == ChangeKind.ServerRemove));
        w.Close();
    }

    [AvaloniaFact]
    public void Without_a_command_the_lines_are_shown_and_taken_out()
    {
        var (w, _) = Show(command: false);
        var d = Review(w);
        Tick(d, 0, 2);
        Ui.WaitUntil(() => Ui.Texts(d).Any(t => t.EndsWith(" · 2 lines removed", StringComparison.Ordinal)));
        Shot(d, "unused-servers-lines");
        Ui.Click(Ui.Button(d, "Remove 2 servers"));
        Ui.WaitUntil(() => _rescans == 1);
        Assert.Empty(_ran);
        Assert.Equal(["postgres"], McpServers.InFile(Servers).Select(s => s.Name));
        w.Close();
    }

    [AvaloniaFact]
    public void The_first_command_that_fails_ends_it_and_shows_what_the_app_said()
    {
        var (w, _) = Show(command: true, code: 1);
        var d = Review(w);
        Tick(d, 0, 1);
        Ui.Click(Ui.Button(d, "Remove 2 servers"));
        Ui.WaitUntil(() => w.OwnedWindows.Any(o => Ui.Texts(o).Contains("Could not remove github")));
        Assert.Contains("No such server", Ui.Texts(w.OwnedWindows[0]));
        Assert.Single(_ran);
        Assert.Empty(ChangeBackups.List(DataFolder.Backups));
        w.OwnedWindows[0].Close();
        Ui.WaitUntil(() => _rescans == 1);
        w.Close();
    }

    [AvaloniaFact]
    public void Unused_plugins_say_what_they_hold_and_cancel_runs_nothing()
    {
        var (w, _) = Show(command: true);
        var d = Review(w, plugins: true);
        Assert.Contains("1 skill · 1 server", Ui.Texts(d));
        Tick(d, 0);
        Ui.WaitUntil(() => Ui.Texts(d).Contains("demo plugin uninstall kit@market"));
        Shot(d, "unused-plugins");
        Ui.Click(Ui.Button(d, "Cancel"));
        Ui.WaitUntil(() => w.OwnedWindows.Count == 0);
        Assert.Empty(_ran);

        d = Review(w, plugins: true);
        Tick(d, 0);
        Ui.Click(Ui.Button(d, "Remove 1 plugin"));
        Ui.WaitUntil(() => _rescans == 1);
        Assert.Equal(["demo plugin uninstall kit@market"], _ran);
        w.Close();
    }

    [AvaloniaFact]
    public void A_plugins_server_opens_the_plugin()
    {
        var (w, _) = Show(command: true);
        Ui.Click(Ui.Button(Review(w), "Open plugin"));
        Ui.WaitUntil(() => _went.Contains("open kit@market"));
        Assert.Empty(w.OwnedWindows);
        w.Close();
    }
}
