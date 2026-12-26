// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using AiStackprint.Services;
using AiStackprint.Ui;

using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;

using Xunit;

namespace AiStackprint.App.Tests;

/// <summary>History: the changes by day with why Restore is off, the older backups, the Agents sync filter, and a row's details.</summary>
public sealed class HistoryViewTests
{
    private static Ctx Context() => new(new AppState(), new Window(), _ => { }, () => { });

    /// <summary>A saved config (unchanged), a removed skill whose place is taken, logs moved to the Recycle Bin, and an older config backup.</summary>
    private static void Changes(FakeHome home)
    {
        var file = Path.Combine(home.Root, ".claude", "settings.json");
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, "{}");
        ConfigEditor.Save(file, "{ \"cleanupPeriodDays\": 90 }", ConfigEditor.StampOf(file), new ChangeNote("Claude Code", "settings.json", "cleanupPeriodDays set to 90"));

        var skill = Path.Combine(home.Root, ".gemini", "skills", "old-notes");
        Directory.CreateDirectory(skill);
        File.WriteAllText(Path.Combine(skill, "SKILL.md"), "notes");
        SkillManager.Remove(new Item("Skill", "old-notes", "", "Gemini CLI", "User", Path.Combine(skill, "SKILL.md")), new ChangeNote("Gemini CLI", "old-notes", "Moved to the backups folder"));
        Directory.CreateDirectory(skill);
        File.WriteAllText(Path.Combine(skill, "SKILL.md"), "a new one");

        ChangeBackups.Note(DataFolder.Backups, ChangeKind.Trash, new ChangeNote("Claude Code", "23 files · 41 MB", "a.jsonl, b.jsonl and 21 more"), DateTime.Now);
        var older = Directory.CreateDirectory(Path.Combine(DataFolder.Backups, "configs", "20261202-081400-118")).FullName;
        File.WriteAllText(Path.Combine(older, "mcp.json"), "{}");
    }

    [AvaloniaFact]
    public void The_page_lists_todays_changes_says_why_restore_is_off_and_lists_older_backups()
    {
        using var home = new FakeHome();
        Changes(home);
        var w = Ui.Show(new HistoryView(Context()).Build());
        Ui.WaitUntil(() => Ui.Texts(w).Contains("Unchanged since"), 15000);   // read under Busy

        var texts = Ui.Texts(w);
        Assert.Contains("Today · 3", texts);
        Assert.Contains("Config file", texts);
        Assert.Contains("cleanupPeriodDays set to 90", texts);
        Assert.Contains("A skill named old-notes is there now", texts);
        Assert.Contains(texts, t => t.StartsWith("In the ", StringComparison.Ordinal));
        Assert.Contains("Older backups · 1", texts);
        Assert.Contains("mcp.json", texts);
        Assert.Contains(texts, t => t.StartsWith("Backups take ", StringComparison.Ordinal));
        var restores = w.GetVisualDescendants().OfType<Button>().Where(b => Ui.Texts(b).Contains("Restore…")).ToList();
        Assert.Equal(2, restores.Count);   // none for the logs in the Recycle Bin
        Assert.Equal(1, restores.Count(b => b.IsEnabled));
    }

    [AvaloniaFact]
    public void Only_agents_sync_hides_the_other_changes()
    {
        using var home = new FakeHome();
        Changes(home);
        var file = Path.Combine(home.Root, "GEMINI.md");
        File.WriteAllText(file, "old");
        SetupSync.Write([new SetupWrite(file, "new")], DataFolder.Backups, null, "Gemini CLI", "Global instructions", "Instruction file · changes saved");
        var view = new HistoryView(Context());
        view.Only(ChangeKind.Sync);
        var w = Ui.Show(view.Build());
        Ui.WaitUntil(() => Ui.Texts(w).Contains("Global instructions"), 15000);

        var texts = Ui.Texts(w);
        Assert.DoesNotContain("settings.json", texts);
        Assert.DoesNotContain(texts, t => t.StartsWith("Older backups", StringComparison.Ordinal));   // only without filters
    }

    [AvaloniaFact]
    public void The_page_says_nothing_yet_when_nothing_was_changed()
    {
        using var home = new FakeHome();
        var w = Ui.Show(new HistoryView(Context()).Build());
        Ui.WaitUntil(() => Ui.Texts(w).Any(t => t.StartsWith("Nothing yet.", StringComparison.Ordinal)), 15000);
        w.Width = 700;   // narrower than the text on one line
        Avalonia.Threading.Dispatcher.UIThread.RunJobs();
        w.UpdateLayout();

        var text = w.GetVisualDescendants().OfType<TextBlock>().Single(t => t.Text?.StartsWith("Nothing yet.", StringComparison.Ordinal) == true);
        var card = text.FindAncestorOfType<Border>()!;
        Assert.True(Avalonia.VisualExtensions.TranslatePoint(text, new Avalonia.Point(text.Bounds.Width, 0), card)?.X <= card.Bounds.Width, "the text wraps inside its card");
    }

    [AvaloniaFact]
    public void A_rows_details_show_the_files_the_command_and_why_restore_is_off()
    {
        var c = new ChangeRecord(new DateTime(2026, 12, 19, 11, 5, 0, DateTimeKind.Local), "Claude Code", "pdf-tools", "git pull --ff-only: a1b2c3d → e4f5a6b",
            [new ChangeEntry(Path.Combine("home", "skills", "pdf-tools"), "1/pdf-tools", "stamp", true)])
        {
            Kind = ChangeKind.SkillUpdate,
            Command = ["git", "-C", "pdf-tools", "pull", "--ff-only"],
            Folder = Path.Combine("backups", "skill-update-20261219-110500")
        };
        var w = HistoryDetails.Build(c, "Changed since: edited 19 Dec 12:40", HistoryView.Kind(c.Kind).Label, () => { });
        w.Show();

        var texts = Ui.Texts(w);
        Assert.Contains("Updated skill: git pull --ff-only: a1b2c3d → e4f5a6b", texts);
        Assert.Contains("git -C pdf-tools pull --ff-only", texts);
        Assert.Contains(texts, t => t.StartsWith("Backup: ", StringComparison.Ordinal) && t.EndsWith("pdf-tools", StringComparison.Ordinal));
        Assert.Contains("Changed since: edited 19 Dec 12:40", texts);
        Assert.False(w.GetVisualDescendants().OfType<Button>().Single(b => Ui.Texts(b).Contains("Restore…")).IsEnabled);
        w.Close();
    }

    [Fact]
    public void Days_are_named_today_yesterday_or_by_date()
    {
        var today = new DateTime(2026, 12, 19, 0, 0, 0, DateTimeKind.Local);
        Assert.Equal("Today", HistoryView.Day(today, today));
        Assert.Equal("Yesterday", HistoryView.Day(today.AddDays(-1), today));
        Assert.Equal(new DateTime(2026, 12, 12, 0, 0, 0, DateTimeKind.Local).ToString("ddd d MMM", System.Globalization.CultureInfo.CurrentCulture), HistoryView.Day(new DateTime(2026, 12, 12, 0, 0, 0, DateTimeKind.Local), today));
        Assert.EndsWith("2025", HistoryView.Day(new DateTime(2025, 12, 12, 0, 0, 0, DateTimeKind.Local), today));
    }
}
