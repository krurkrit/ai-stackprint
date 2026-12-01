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
