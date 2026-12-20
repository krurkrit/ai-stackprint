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

    private Ctx Context(Action<string>? history = null)
    {
        AppDefinition App(string id) => new() { Id = id, Name = id.ToUpperInvariant(), Skills = [new SkillSource { Level = "User", Path = Path.Combine(_dir, id) }] };
        var s = new AppState
        {
            Defs = [App("a"), App("b")],
            Apps = [new AppInfo("a", "A", "agent", null, true, null), new AppInfo("b", "B", "agent", null, true, null)],
            Items = [Skill("a", "deploy", "x"), Skill("a", "review", "old"), Skill("b", "review", "new"), Skill("a", "identical", "s"), Skill("b", "identical", "s")]
        };
        return new Ctx(s, new Window(), _ => { }, () => { }) { BrowseHistory = history ?? (_ => { }) };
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

    private static List<CodeView> Editors(Window w) => [.. w.GetVisualDescendants().OfType<CodeView>()];

    [AvaloniaFact]
    public void The_compare_page_shows_both_versions_as_editors_with_the_differences_counted()
    {
        var ctx = Context();
        var w = Ui.Show(new SetupDiffView(ctx).Build("Skills|review"));
        Ui.WaitUntil(() => Ui.Texts(w).Contains("1 difference"), 15000);

        var texts = Ui.Texts(w);
        Assert.Contains("Agents sync", texts);
        Assert.Contains("review", texts);
        var editors = Editors(w);
        Assert.Equal(2, editors.Count);
        Assert.Equal(["new", "old"], editors.Select(e => e.Text.Trim()).Order().ToArray());   // which is on the left depends on which copy is the most common
        Assert.All(editors, e => Assert.False(e.ReadOnly));
        Assert.False(Ui.Button(w, "Save").IsEnabled);   // nothing typed yet
        Assert.False(Ui.Button(w, "Discard").IsEnabled);
    }

    [AvaloniaFact]
    public void Typing_in_a_side_enables_its_Save_and_Discard_and_Discard_puts_the_text_back()
    {
        var w = Ui.Show(new SetupDiffView(Context()).Build("Skills|review"));
        Ui.WaitUntil(() => Ui.Texts(w).Contains("1 difference"), 15000);
        var left = Editors(w)[0];
        var before = left.Text;

        left.Text = before + "\nmore";
        Ui.WaitUntil(() => Ui.Texts(w).Contains("● changed"), 5000);

        Assert.True(Ui.Button(w, "Save").IsEnabled);
        Assert.True(Ui.Button(w, "Discard").IsEnabled);
        Ui.Click(Ui.Button(w, "Discard"));
        Ui.WaitUntil(() => !Ui.Texts(w).Contains("● changed"), 5000);
        Assert.Equal(before.Trim(), Editors(w)[0].Text.Trim());
    }

    [AvaloniaFact]
    public void A_skill_the_app_lacks_gets_a_new_copy_side_that_Save_creates()
    {
        var ctx = Context();
        ctx.S.Defs[1].SharedSkills = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());   // not the real home folder
        var view = new SetupDiffView(ctx);
        var w = Ui.Show(view.Build("Skills|deploy|b"));
        Ui.WaitUntil(() => Ui.Texts(w).Contains("B does not have this skill."), 15000);

        var texts = Ui.Texts(w);
        Assert.Contains("New copy for B", texts);
        Assert.DoesNotContain("Copy to B", texts);   // Save on the new side creates it
        Assert.Equal(2, Editors(w).Count);
        var saves = w.GetVisualDescendants().OfType<Button>().Where(b => b.Content as string == "Save").ToList();
        Assert.Equal([false, true], saves.Select(b => b.IsEnabled).ToArray());   // the existing copy has no edits; the new one can be created as it is
    }

    [AvaloniaFact]
    public void An_instruction_file_the_app_lacks_gets_a_new_copy_side()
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

            Assert.Contains("New copy for B", Ui.Texts(w));
            Assert.DoesNotContain("Copy to B", Ui.Texts(w));
            Assert.Contains("rules", Editors(w).Select(e => e.Text.Trim()));   // the new copy starts as the other side's text
        }
        finally
        {
            Directory.Delete(dir, true);
        }
    }

    [AvaloniaFact]
    public void Leaving_the_page_with_typed_text_is_noticed()
    {
        var view = new SetupDiffView(Context());
        var w = Ui.Show(view.Build("Skills|review"));
        Ui.WaitUntil(() => Ui.Texts(w).Contains("1 difference"), 15000);
        Assert.False(view.HasEdits);

        Editors(w)[0].Text += "\nmore";

        Assert.True(view.HasEdits);
    }

    [AvaloniaFact]
    public void The_compare_page_offers_to_replace_the_clicked_apps_whole_skill()
    {
        var w = Ui.Show(new SetupDiffView(Context()).Build("Skills|review|a"));
        Ui.WaitUntil(() => Ui.ButtonTexts(w).Contains("Replace A's copy…"), 15000);

        Assert.Contains(Ui.Texts(w), t => t.StartsWith("Replace all of ", StringComparison.Ordinal) && t.EndsWith(": 1 changed.", StringComparison.Ordinal));
    }

    [AvaloniaFact]
    public void The_backups_button_opens_history_showing_only_agents_sync()
    {
        using var home = new FakeHome();
        string? shown = null;
        var w = Ui.Show(new SetupSyncView(Context(c => shown = c)).Build());
        Ui.WaitUntil(() => Ui.Texts(w).Contains("Skills"), 15000);

        Ui.Click(w.GetVisualDescendants().OfType<Button>().First(b => Ui.Texts(b).Contains("Backups")));
        Assert.Equal("Agents sync", shown);
    }
}
