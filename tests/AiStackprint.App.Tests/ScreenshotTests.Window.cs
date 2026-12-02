// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Globalization;
using System.Text.Json;

using AiStackprint.Ui;

using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;

using Xunit;

namespace AiStackprint.App.Tests;

public sealed partial class ScreenshotTests
{
    /// <summary>
    /// The whole window on a made-up home (<see cref="FakeHome"/>) with three weeks of Claude Code logs: the Usage page with its By day bars,
    /// Usage › Claude Code, and the app page with config files to filter by level and project.
    /// </summary>
    [AvaloniaFact]
    public void Pages_with_usage_and_config_files_in_light_and_dark()
    {
        Assert.SkipUnless(_out != null, "Set STACKPRINT_SHOTS to a folder to write screenshots.");
        using var home = new FakeHome();
        home.Write(".claude/projects/-work-demo/history.jsonl", History());
        for (var i = 0; i < 40; i++)
        {
            home.Write($".claude/projects/-work-{(i % 3 == 0 ? "shop" : i % 3 == 1 ? "notes" : "demo")}/s{i:00}.jsonl", Session(i));
        }

        home.Write("work/demo/CLAUDE.md", "# Demo\nRun the tests first.\n");   // a project file beside the user ones: the app page's Level and Project filters show
        home.Write("work/demo/.claude/settings.json", """{ "model": "claude-sonnet-5-5" }""");
        foreach (var theme in _themes)
        {
            var t = theme.ToLowerInvariant();
            home.Write(".ai-stackprint/settings.json", $$"""{ "theme": "{{theme}}" }""");
            var w = new MainWindow
            {
                Width = 1280,
                Height = 1100
            };
            w.Show();
            WaitLoaded(w);

            Ui.Click(Nav(w, "Usage"));
            Ui.WaitUntil(() => Ui.Texts(w).Contains("By app"), 15000);
            Shot(w, $"window-usage-{t}");

            Ui.ClickText(w, "Claude Code", Ui.Texts(w).Count(s => s == "Claude Code") - 1);   // the By app row, after the chart legend
            Ui.WaitUntil(() => Ui.Texts(w).Contains("By model"), 15000);
            Shot(w, $"window-usage-claude-code-{t}");

            Ui.Click(Nav(w, "Logs"));
            Ui.WaitUntil(() => Ui.Texts(w).Any(s => s.Contains(" sessions, by weekday", StringComparison.Ordinal)), 15000);
            Shot(w, $"window-logs-{t}");

            Ui.Click(Nav(w, "Apps"));
            WaitLoaded(w);
            Ui.ClickText(w, "Claude Code");
            Ui.WaitUntil(() => Ui.Texts(w).Contains("Instructions & settings"), 15000);
            Shot(w, $"window-app-claude-code-{t}");
            w.Close();
        }

        Toast.Host = null;
    }

    private static Button Nav(Window w, string label) =>
        w.GetVisualDescendants().OfType<Button>().First(b => b.GetVisualDescendants().OfType<TextBlock>().Any(t => t.Text == label || (t.Text?.StartsWith(label + " ·", StringComparison.Ordinal) ?? false)));

    /// <summary>One session file: a few replies on one day, spread over some minutes, in a project (its folder is <c>cwd</c>); length and size differ from one session to the next.</summary>
    private static string Session(int i)
    {
        var project = i % 3 == 0 ? "shop" : i % 3 == 1 ? "notes" : "demo";
        var start = DateTime.UtcNow.Date.AddDays(-((i * 5) % 28) - 1).AddHours(8 + ((i * 7) % 10)).AddMinutes((i * 13) % 50);
        var replies = 2 + ((i * 11) % 9);
        var lines = Enumerable.Range(0, replies).Select(r => JsonSerializer.Serialize(new
        {
            type = "assistant",
            timestamp = start.AddMinutes(r * (3 + (i % 7) * (i % 4 == 0 ? 6 : 1))).ToString("O", CultureInfo.InvariantCulture),
            cwd = "/work/" + project,
            message = new
            {
                id = $"s{i}-{r}",
                role = "assistant",
                model = "claude-opus-5-5",
                content = new object[] { new { type = "text", text = "Done." } },
                usage = new { input_tokens = 8_000 + (i * 1_300 % 25_000), output_tokens = 2_000 + (i * 700 % 9_000), cache_read_input_tokens = 40_000, cache_creation_input_tokens = 2_000 }
            }
        }));
        return string.Join('\n', lines) + "\n";
    }

    /// <summary>A reply a day or so over the last 20 days, with more use on some days than others, in two models.</summary>
    private static string History()
    {
        var lines = new List<string>();
        for (var d = 1; d <= 20; d++)
        {
            if (d % 6 == 0)
            {
                continue;   // a day off
            }

            var at = DateTime.UtcNow.Date.AddDays(-d).AddHours(10).ToString("O", CultureInfo.InvariantCulture);
            var scale = 1 + ((d * 7) % 5);
            lines.Add(JsonSerializer.Serialize(new
            {
                type = "assistant",
                timestamp = at,
                message = new
                {
                    id = "h" + d,
                    role = "assistant",
                    model = d % 3 == 0 ? "claude-sonnet-5-5" : "claude-opus-5-5",
                    content = new object[] { new { type = "text", text = "Done." } },
                    usage = new
                    {
                        input_tokens = 20_000 * scale,
                        output_tokens = 6_000 * scale,
                        cache_read_input_tokens = 90_000 * scale,
                        cache_creation_input_tokens = 4_000 * scale
                    }
                }
            }));
        }

        return string.Join('\n', lines) + "\n";
    }
}
