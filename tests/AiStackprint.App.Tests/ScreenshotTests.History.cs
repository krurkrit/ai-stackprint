// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using AiStackprint.Services;
using AiStackprint.Ui;

using Avalonia.Headless.XUnit;

using Xunit;

namespace AiStackprint.App.Tests;

public sealed partial class ScreenshotTests
{
    [AvaloniaFact]
    public void History_page_in_light_and_dark()
    {
        Assert.SkipUnless(_out != null, "Set STACKPRINT_SHOTS to a folder to write screenshots.");
        using var home = new FakeHome();
        HistorySamples(home.Root);
        var x = Context(State());
        foreach (var theme in _themes)
        {
            Style(theme);
            var w = Open(new HistoryView(x).Build(), 1280, 1000);
            Ui.WaitUntil(() => Ui.Texts(w).Contains("Unchanged since"), 15000);   // read under Busy
            Settle();
            Shot(w, $"page-history-{theme.ToLowerInvariant()}");
            w.Close();
        }
    }

    /// <summary>Changes like the mockup's: a saved config, a skill update changed since, an Agents sync replace and its restore, a removed skill, logs to the bin, a plugin removed.</summary>
    private static void HistorySamples(string root)
    {
        string Write(string rel, string text)
        {
            var path = Path.Combine(root, rel);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, text);
            return path;
        }

        var settings = Write(Path.Combine(".claude", "settings.json"), "{}");
        ConfigEditor.Save(settings, "{ \"cleanupPeriodDays\": 90 }", ConfigEditor.StampOf(settings), new ChangeNote("Claude Code", "settings.json", "cleanupPeriodDays set to 90 (Health › Set to 90 days)"));

        var pdf = Path.GetDirectoryName(Write(Path.Combine(".claude", "skills", "pdf-tools", "SKILL.md"), "v1"))!;
        var when = DateTime.Now;
        var change = UpdateManager.Backup(pdf, DataFolder.Backups, when);
        UpdateManager.Record(change, pdf, new ChangeNote("Claude Code", "pdf-tools", "git pull --ff-only: a1b2c3d → e4f5a6b"), UpdateManager.GitCommand(pdf), when);
        File.WriteAllText(Path.Combine(pdf, "SKILL.md"), "edited by hand");

        var review = Path.GetDirectoryName(Write(Path.Combine(".codex", "skills", "review", "SKILL.md"), "old"))!;
        var source = Path.GetDirectoryName(Write(Path.Combine(".claude", "skills", "review", "SKILL.md"), "new"))!;
        var codex = new AppDefinition { Id = "codex", Name = "Codex", Skills = [new SkillSource { Level = "User", Path = Path.Combine(root, ".codex", "skills") }] };
        SetupSync.Replace(source, review, codex, null, DataFolder.Backups, "review");
        ChangeBackups.Restore(ChangeBackups.List(DataFolder.Backups).First(c => c.Kind == ChangeKind.Sync), DataFolder.Backups);

        var notes = Write(Path.Combine(".gemini", "skills", "old-notes", "SKILL.md"), "notes");
        SkillManager.Remove(new Item("Skill", "old-notes", "", "Gemini CLI", "User", notes), new ChangeNote("Gemini CLI", "old-notes", "Moved to the backups folder"));
        ChangeBackups.Note(DataFolder.Backups, ChangeKind.Trash, new ChangeNote("Claude Code", "23 files · 41 MB", "1a2b.jsonl, 3c4d.jsonl, 5e6f.jsonl and 20 more"), DateTime.Now);
        string[] uninstall = ["claude", "plugin", "uninstall", "git-helper@mk", "--scope", "user"];
        ChangeBackups.Note(DataFolder.Backups, ChangeKind.PluginRemove, new ChangeNote("Claude Code", "git-helper@mk", string.Join(' ', uninstall)), DateTime.Now, command: uninstall);
        Write(Path.Combine(".ai-stackprint", "backups", "configs", "20261202-081400-118", "settings.json"), "{}");
    }
}
