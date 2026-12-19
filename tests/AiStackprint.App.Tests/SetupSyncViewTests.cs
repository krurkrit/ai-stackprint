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

/// <summary>Agents sync: the grid names what differs or is missing, hides what is the same, and opens a cell's detail.</summary>
public sealed class SetupSyncViewTests : IDisposable
{
    private readonly string _dir = Directory.CreateTempSubdirectory("sync-view-").FullName;

    public void Dispose() => Directory.Delete(_dir, true);

    private Item Skill(string app, string name, string body)
    {
        var folder = Directory.CreateDirectory(Path.Combine(_dir, app, name)).FullName;
        var file = Path.Combine(folder, "SKILL.md");
        File.WriteAllText(file, body);
        return new Item("Skill", name, "", app, "User", file) { App = app };
    }

    private Ctx Context()
    {
        AppDefinition App(string id) => new() { Id = id, Name = id.ToUpperInvariant(), Skills = [new SkillSource { Level = "User", Path = Path.Combine(_dir, id) }] };
        var s = new AppState
        {
            Defs = [App("a"), App("b")],
            Apps = [new AppInfo("a", "A", "agent", null, true, null), new AppInfo("b", "B", "agent", null, true, null)],
            Items = [Skill("a", "deploy", "x"), Skill("a", "review", "old"), Skill("b", "review", "new"), Skill("a", "identical", "s"), Skill("b", "identical", "s")]
        };
        return new Ctx(s, new Window(), _ => { }, () => { });
    }

    [AvaloniaFact]
    public void The_grid_shows_rows_that_differ_or_are_missing_and_hides_the_same()
    {
        var w = Ui.Show(new SetupSyncView(Context()).Build());
        Ui.WaitUntil(() => Ui.Texts(w).Contains("Skills"), 15000);

        var texts = Ui.Texts(w);
        Assert.Contains("deploy", texts);
        Assert.Contains("review", texts);
        Assert.DoesNotContain("identical", texts);   // the same everywhere: hidden while "Only rows that differ" is on
        Assert.Contains("1 same", texts);   // the filter for same rows: off, so "identical" stays hidden
        Assert.Contains("1 differ", texts);
        Assert.Contains("1 missing", texts);
        Assert.Contains("2 versions", texts);   // what differs in the review row
        Assert.Contains("1 missing", texts);
    }

    [AvaloniaFact]
    public void The_compare_page_has_a_breadcrumb_and_shows_both_versions_side_by_side()
    {
        var ctx = Context();
        var w = Ui.Show(new SetupDiffView(ctx).Build("Skills|review"));
        Ui.WaitUntil(() => Ui.Texts(w).Contains("1 difference"), 15000);

        var texts = Ui.Texts(w);
        Assert.Contains("Agents sync", texts);
        Assert.Contains("review", texts);
        Assert.Contains("old", texts);
        Assert.Contains("new", texts);
    }

    [AvaloniaFact]
    public void The_compare_page_offers_to_copy_a_skill_to_the_app_that_lacks_it()
    {
        var ctx = Context();
        ctx.S.Defs[1].SharedSkills = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());   // not the real home folder
        var w = Ui.Show(new SetupDiffView(ctx).Build("Skills|deploy|b"));
        Ui.WaitUntil(() => Ui.Texts(w).Contains("B does not have this skill."), 15000);

        Assert.Contains("Copy to B", Ui.Texts(w));
    }

    [AvaloniaFact]
    public void The_compare_page_offers_to_copy_the_instruction_file_to_the_app_that_lacks_it()
    {
        var ctx = Context();
        var dir = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());   // not the real home folder
        Directory.CreateDirectory(dir);
        var mine = Path.Combine(dir, "a.md");
        File.WriteAllText(mine, "rules");
        ctx.S.Defs[0].Configs = [new ConfigFile { Kind = "instructions", Level = "User", Path = mine }];
        ctx.S.Defs[1].Configs = [new ConfigFile { Kind = "instructions", Level = "User", Path = Path.Combine(dir, "b.md") }];
        ctx.S.Items.Add(new Item("Config", "a.md", "Instructions", "a", "User", mine) { App = "a" });

        try
        {
            var w = Ui.Show(new SetupDiffView(ctx).Build("Instructions|Global instructions|b"));
            Ui.WaitUntil(() => Ui.Texts(w).Contains("B has no instruction file."), 15000);

            Assert.Contains("Copy to B", Ui.Texts(w));
        }
        finally
        {
            Directory.Delete(dir, true);
        }
    }

    [AvaloniaFact]
    public void The_compare_page_offers_to_replace_the_clicked_apps_whole_skill()
    {
        var w = Ui.Show(new SetupDiffView(Context()).Build("Skills|review|a"));
        Ui.WaitUntil(() => Ui.ButtonTexts(w).Contains("Replace A's copy…"), 15000);

        Assert.Contains(Ui.Texts(w), t => t.StartsWith("Replace all of ", StringComparison.Ordinal) && t.EndsWith(": 1 changed.", StringComparison.Ordinal));
    }

    [AvaloniaFact]
    public void The_backups_dialog_lists_what_was_replaced_and_says_when_it_cannot_be_restored()
    {
        using var home = new FakeHome();
        var target = Path.GetDirectoryName(Skill("x", "lint", "old").Path)!;
        var source = Path.GetDirectoryName(Skill("y", "lint", "new").Path)!;
        SetupSync.Replace(source, target, new AppDefinition { Id = "x", Name = "A", Skills = [new SkillSource { Level = "User", Path = Path.Combine(_dir, "x") }] }, null, DataFolder.Backups, "lint");
        var file = Path.Combine(_dir, "GEMINI.md");
        File.WriteAllText(file, "old");
        SetupSync.Write([new SetupWrite(file, "new")], DataFolder.Backups, null, "Gemini CLI", "Global instructions", "Instruction file · changes saved");
        File.WriteAllText(file, "edited by hand");

        var w = SyncBackupsDialog.Build(Context());
        w.Show();
        Ui.WaitUntil(() => Ui.Texts(w).Contains("Unchanged since"), 15000);   // read under Busy

        var texts = Ui.Texts(w);
        Assert.Contains("lint", texts);
        Assert.Contains("Skill · 1 changed", texts);
        Assert.Contains("Unchanged since", texts);
        Assert.Contains(texts, t => t.StartsWith("Changed since: edited", StringComparison.Ordinal));
        Assert.Equal(2, w.GetVisualDescendants().OfType<Button>().Count(b => b.Content is not string && Ui.Texts(b).Contains("Restore…")));
    }

    [AvaloniaFact]
    public void The_agents_sync_tool_bar_counts_the_backups()
    {
        using var home = new FakeHome();
        var w = Ui.Show(new SetupSyncView(Context()).Build());
        Ui.WaitUntil(() => Ui.Texts(w).Contains("Skills"), 15000);

        Assert.Contains(Ui.Texts(w), t => t == "Backups (0)");
    }
}
