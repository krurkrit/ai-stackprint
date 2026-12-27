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
    private DateTime _written = DateTime.UtcNow.AddHours(-1);

    public void Dispose() => Directory.Delete(_dir, true);

    private Item Skill(string app, string name, string body)
    {
        var folder = Directory.CreateDirectory(Path.Combine(_dir, app, name)).FullName;
        var file = Path.Combine(folder, "SKILL.md");
        File.WriteAllText(file, body);
        _written = _written.AddSeconds(1);   // each newer than the last: files written in a row can get the same time on Linux
        File.SetLastWriteTimeUtc(file, _written);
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
    public void The_compare_page_opens_as_the_lined_up_diff_with_Edit_on_each_side()
    {
        var w = Ui.Show(new SetupDiffView(Context()).Build("Skills|review"));
        Ui.WaitUntil(() => Ui.Texts(w).Contains("1 difference"), 15000);

        var texts = Ui.Texts(w);
        Assert.Contains("Agents sync", texts);
        Assert.Contains("old", texts);   // both versions' lines are text in the aligned rows, not editors
        Assert.Contains("new", texts);
        Assert.Empty(Editors(w));
        Assert.Equal(2, Ui.Buttons(w, "Edit").Count);
        Assert.Contains(texts, t => t.Contains(" · A (the most common copy) against B", StringComparison.Ordinal) || t.Contains(" · B (the most common copy) against A", StringComparison.Ordinal));
    }

    [AvaloniaFact]
    public void Edit_turns_a_side_into_an_editor_and_Done_lines_the_rows_up_with_the_text_in_them()
    {
        var view = new SetupDiffView(Context());
        var w = Ui.Show(view.Build("Skills|review"));
        Ui.WaitUntil(() => Ui.Texts(w).Contains("1 difference"), 15000);

        Ui.Click(Ui.Button(w, "Edit"));
        Ui.WaitUntil(() => Editors(w).Count == 2, 5000);
        var editors = Editors(w);
        Assert.Equal([false, true], editors.Select(e => e.ReadOnly).Order().ToArray());   // only the side being edited can be typed in
        var typing = editors.Single(e => !e.ReadOnly);
        typing.Text += "\nmore";
        Ui.WaitUntil(() => Ui.Texts(w).Contains("● changed"), 5000);
        Assert.True(view.HasEdits);

        Ui.Click(Ui.Button(w, "Done"));
        Ui.WaitUntil(() => Editors(w).Count == 0, 5000);
        Assert.Contains("more", Ui.Texts(w));   // the typed line is in the aligned rows
        Assert.Contains("Save changes", Ui.ButtonTexts(w));
    }

    [AvaloniaFact]
    public void Discard_puts_a_sides_text_back()
    {
        var view = new SetupDiffView(Context());
        var w = Ui.Show(view.Build("Skills|review"));
        Ui.WaitUntil(() => Ui.Texts(w).Contains("1 difference"), 15000);
        Ui.Click(Ui.Button(w, "Edit"));
        Ui.WaitUntil(() => Editors(w).Count == 2, 5000);
        Editors(w).Single(e => !e.ReadOnly).Text += "\nmore";
        Assert.True(Ui.Button(w, "Discard").IsEnabled);   // enabled as soon as Edit is pressed, before any typing

        Ui.Click(Ui.Button(w, "Discard"));

        Ui.WaitUntil(() => !view.HasEdits && Editors(w).Count == 0, 5000);   // Discard also ends editing: the lined-up view is back
        Assert.DoesNotContain("more", Ui.Texts(w));
    }

    [AvaloniaFact]
    public void An_arrow_puts_a_change_in_the_other_sides_text_and_Save_changes_waits_for_a_confirm()
    {
        var view = new SetupDiffView(Context());
        var w = Ui.Show(view.Build("Skills|review"));
        Ui.WaitUntil(() => Ui.Texts(w).Contains("1 difference"), 15000);
        var arrow = w.GetVisualDescendants().OfType<Button>().First(b => b.GetValue(ToolTip.TipProperty) is string tip && tip.StartsWith("Copy this change from the left", StringComparison.Ordinal));

        Ui.Click(arrow);

        Ui.WaitUntil(() => view.HasEdits, 5000);
        Ui.WaitUntil(() => Ui.ButtonTexts(w).Contains("Save changes"), 5000);
        Assert.Contains("Discard", Ui.ButtonTexts(w));
    }

    private Ctx ThreeVersions()
    {
        var ctx = Context();
        AppDefinition App(string id) => new() { Id = id, Name = id.ToUpperInvariant(), Skills = [new SkillSource { Level = "User", Path = Path.Combine(_dir, id) }] };
        ctx.S.Defs = [.. ctx.S.Defs, App("c"), App("d")];
        ctx.S.Apps = [.. ctx.S.Apps, new AppInfo("c", "C", "agent", null, true, null), new AppInfo("d", "D", "agent", null, true, null)];
        ctx.S.Items.Add(Skill("c", "review", "old"));    // a and c hold the same copy of review, b another, d a third
        ctx.S.Items.Add(Skill("d", "review", "third"));
        return ctx;
    }

    [AvaloniaFact]
    public void A_version_several_apps_hold_offers_which_apps_the_edits_are_saved_to_while_editing()
    {
        var w = Ui.Show(new SetupDiffView(ThreeVersions()).Build("Skills|review|a"));
        Ui.WaitUntil(() => Ui.Texts(w).Contains("A, C"), 15000);
        Assert.Empty(w.GetVisualDescendants().OfType<FilterMenu>());   // not until a side is edited

        Ui.Click(Ui.Buttons(w, "Edit")[0]);
        Ui.WaitUntil(() => w.GetVisualDescendants().OfType<FilterMenu>().Any(m => Ui.Texts(m).Contains("Save to: all 2")), 5000);

        Assert.Single(w.GetVisualDescendants().OfType<FilterMenu>());   // the side held by two apps; the others have none
    }

    [AvaloniaFact]
    public void A_sides_title_is_a_drop_down_of_the_copies_and_picking_one_shows_it_there()
    {
        var w = Ui.Show(new SetupDiffView(ThreeVersions()).Build("Skills|review|a"));
        Ui.WaitUntil(() => Ui.Texts(w).Contains("A, C"), 15000);
        var pickers = w.GetVisualDescendants().OfType<ComboBox>().ToList();

        Assert.Equal(2, pickers.Count);
        Assert.Equal(3, pickers[1].ItemCount);   // A, C · D (the newest) · B
        Assert.Contains("D", Ui.Texts(w));   // the newest of the others is on the right at first
        Assert.DoesNotContain("new", Ui.Texts(w));

        pickers[1].SelectedIndex = 2;   // B goes to the right

        Ui.WaitUntil(() => Ui.Texts(w).Contains("B") && Ui.Texts(w).Contains("new"), 5000);
        Assert.Contains("A, C", Ui.Texts(w));   // the left is as it was
    }

    [AvaloniaFact]
    public void Picking_the_copy_shown_on_the_other_side_swaps_the_sides()
    {
        var w = Ui.Show(new SetupDiffView(ThreeVersions()).Build("Skills|review|a"));
        Ui.WaitUntil(() => Ui.Texts(w).Contains("A, C"), 15000);
        var before = Ui.Texts(w).Where(t => t is "A, C" or "B").ToList();

        var left = w.GetVisualDescendants().OfType<ComboBox>().First();
        left.SelectedIndex = left.SelectedIndex == 0 ? 1 : 0;   // the copy that is on the right

        Ui.WaitUntil(() => Ui.Texts(w).Where(t => t is "A, C" or "B").SequenceEqual(before.AsEnumerable().Reverse()), 5000);
    }

    [AvaloniaFact]
    public void While_editing_the_arrows_are_in_the_middle_between_the_two_editors()
    {
        var w = Ui.Show(new SetupDiffView(Context()).Build("Skills|review"));
        Ui.WaitUntil(() => Ui.Texts(w).Contains("1 difference"), 15000);
        Ui.Click(Ui.Buttons(w, "Edit")[0]);
        Ui.WaitUntil(() => Editors(w).Count == 2, 5000);
        Ui.WaitUntil(() => w.GetVisualDescendants().OfType<Button>().Any(b => b.IsEffectivelyVisible && b.GetValue(ToolTip.TipProperty) is string t && t.StartsWith("Copy this change", StringComparison.Ordinal)), 5000);

        var editors = Editors(w);
        var left = Avalonia.VisualExtensions.TranslatePoint(editors[0], new Avalonia.Point(editors[0].Bounds.Width, 0), w)!.Value.X;
        var right = Avalonia.VisualExtensions.TranslatePoint(editors[1], new Avalonia.Point(0, 0), w)!.Value.X;
        var arrows = w.GetVisualDescendants().OfType<Button>().Where(b => b.IsEffectivelyVisible && b.GetValue(ToolTip.TipProperty) is string t && t.StartsWith("Copy this change", StringComparison.Ordinal)).ToList();

        Assert.NotEmpty(arrows);
        Assert.All(arrows, a =>
        {
            var x = Avalonia.VisualExtensions.TranslatePoint(a, new Avalonia.Point(a.Bounds.Width / 2, 0), w)!.Value.X;
            Assert.InRange(x, left, right);   // in the gutter, not inside an editor
        });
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
        var saves = Ui.Buttons(w, "Save");
        Assert.True(Assert.Single(saves).IsEnabled);   // the new copy can be created as it is
        Assert.Single(Ui.Buttons(w, "Edit"));   // the existing copy is read-only until Edit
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

        Ui.Click(Ui.Button(w, "Edit"));
        Ui.WaitUntil(() => Editors(w).Count == 2, 5000);
        Editors(w).Single(e => !e.ReadOnly).Text += "\nmore";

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
        Assert.Equal(ChangeKind.Sync, shown);
    }
}
