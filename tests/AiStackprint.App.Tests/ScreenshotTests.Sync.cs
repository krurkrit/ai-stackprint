// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using AiStackprint.Ui;

using Avalonia.Controls;
using Avalonia.Headless.XUnit;

using Xunit;

namespace AiStackprint.App.Tests;

/// <summary>Agents sync: the two-editor compare page with two differing copies of an instruction file.</summary>
public sealed partial class ScreenshotTests
{
    [AvaloniaFact]
    public void Agents_sync_editors_screenshots()
    {
        Assert.SkipUnless(_out != null, "Set STACKPRINT_SHOTS to a folder to write screenshots.");
        var dir = Directory.CreateDirectory(Path.Combine(_tmp, "sync-shots")).FullName;
        var a = Path.Combine(dir, "CLAUDE.md");
        var b = Path.Combine(dir, "AGENTS.md");
        File.WriteAllText(a, "# Rules\n\nUse tabs.\nRun the tests before you commit.\nAsk before deleting files.\n\n## Style\nKeep functions short.\n");
        File.WriteAllText(b, "# Rules\n\nUse spaces.\nRun the tests before you commit.\n\n## Style\nKeep functions short.\nName things plainly.\n");
        foreach (var theme in _themes)
        {
            Style(theme);
            var s = State();
            s.Defs =
            [
                new AppDefinition { Id = "a", Name = "Claude Code", Configs = [new ConfigFile { Kind = "instructions", Level = "User", Path = a }] },
                new AppDefinition { Id = "b", Name = "Codex CLI", Configs = [new ConfigFile { Kind = "instructions", Level = "User", Path = b }] }
            ];
            s.Apps = [new AppInfo("a", "Claude Code", "agent", null, true, null), new AppInfo("b", "Codex CLI", "agent", null, true, null)];
            s.Items = [new Item("Config", "CLAUDE.md", "Instructions", "a", "User", a) { App = "a" }, new Item("Config", "AGENTS.md", "Instructions", "b", "User", b) { App = "b" }];
            var w = new Window { Width = 1300, Height = 1100 };
            var view = new SetupDiffView(Context(s, w));
            w.Content = new Border { Child = view.Build("Instructions|Global instructions|a") }.Themed(Border.BackgroundProperty, W.MainKey);
            w.Show();
            Ui.WaitUntil(() => Ui.Texts(w).Any(t => t.EndsWith("differences", StringComparison.Ordinal)));
            Shot(w, $"agents-sync-editors-{theme.ToLowerInvariant()}");
            w.Close();
        }
    }
}
