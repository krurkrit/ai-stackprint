// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using AiStackprint.Services;
using AiStackprint.Ui;

using Avalonia.Controls;
using Avalonia.Headless.XUnit;

using Xunit;

namespace AiStackprint.App.Tests;

/// <summary>Usage › Lines changed: made-up sessions with edits in two projects.</summary>
public sealed partial class ScreenshotTests
{
    [AvaloniaFact]
    public void Usage_lines_changed_screenshots()
    {
        Assert.SkipUnless(_out != null, "Set STACKPRINT_SHOTS to a folder to write screenshots.");
        var logs = Directory.CreateDirectory(Path.Combine(_tmp, "lines-logs")).FullName;
        for (var i = 0; i < 8; i++)
        {
            File.WriteAllText(Path.Combine(logs, $"l{i}.jsonl"), LinesCardTests.Session(DateTime.Now.AddDays(-i * 2).AddHours(-1)));
        }

        foreach (var theme in _themes)
        {
            Style(theme);
            var s = State();
            s.Defs = [new AppDefinition { Id = "demo", Name = "Demo App", Logs = { new LogSource { Path = logs, Pattern = "*.jsonl", Format = "claude-session" } } }];
            s.Apps = [new AppInfo("demo", "Demo App", "agent", null, true, null)];
            var w = new Window { Width = 1200, Height = 1700 };
            w.Content = new Border { Child = new UsageView(Context(s, w)).Build() }.Themed(Border.BackgroundProperty, W.MainKey);
            w.Show();
            Ui.WaitUntil(() => Ui.Texts(w).Contains("Lines changed"));
            Shot(w, $"usage-lines-changed-{theme.ToLowerInvariant()}");
            w.Close();
        }
    }
}
