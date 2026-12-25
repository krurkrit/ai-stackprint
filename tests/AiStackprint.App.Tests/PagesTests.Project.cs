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

public sealed partial class PagesTests
{
    private AppState TwoApps()
    {
        var s = State();
        s.Defs.Add(new AppDefinition { Id = "cursor", Name = "Cursor", Category = "editor" });
        s.Apps.Add(new AppInfo("cursor", "Cursor", "editor", null, true, null));
        s.Items.Add(Skill("cursor-only", "User", ["Agent"]) with { App = "cursor", Source = "Cursor" });
        return s;
    }

    [AvaloniaFact]
    public void A_project_page_lists_only_its_apps_in_tabs_and_the_Skills_tab_opens_the_list()
    {
        var s = TwoApps();
        s.ProjectApps[s.Projects[0]] = ["claude-code"];
        s.State.ProjectTab = "Skills";
        var (w, x) = Host(s);
        var view = new ProjectView(x, _ => { }, _ => { });
        w.Content = view.Build(s.Projects[0]);
        Settle();
        var tabs = w.GetVisualDescendants().OfType<TabControl>().First();
        Ui.WaitUntil(() => (tabs.Items[1] as TabItem)?.Header as string == "Sessions · 0");   // counted after the page shows
        Assert.Equal(["Overview", "Sessions · 0", "Instructions", "Memory · 0", "Skills · 2", "Commands and agents · 1", "Files · 0", "Servers and hooks"], tabs.Items.OfType<TabItem>().Select(t => t.Header as string));
        Assert.Equal(4, tabs.SelectedIndex);
        Assert.Contains("review", Ui.Texts(w));
        Assert.DoesNotContain("cursor-only", Ui.Texts(w));   // Cursor is not used in this project
        Assert.Contains(Ui.ButtonTexts(w), t => t.EndsWith("Change", StringComparison.Ordinal));

        s.ProjectApps[s.Projects[0]] = ["claude-code", "cursor"];
        w.Content = view.Build(s.Projects[0]);
        Settle();
        Assert.Contains("cursor-only", Ui.Texts(w));
        Assert.Contains("Skills · 3", w.GetVisualDescendants().OfType<TabControl>().First().Items.OfType<TabItem>().Select(t => t.Header as string));
        w.Close();
        Settle();
    }

    [AvaloniaFact]
    public void Choosing_a_tab_remembers_it_and_shows_that_tab()
    {
        var s = TwoApps();
        s.State.ProjectTab = "Overview";
        var (w, _) = Host(s);
        ProjectView? view = null;
        var x = new Ctx(s, w, _ => { }, () => { }) { Refresh = () => w.Content = view!.Build(s.Projects[0]), Limits = new LimitsService(() => s.Settings) };
        view = new ProjectView(x, _ => { }, _ => { });
        x.Refresh();
        Settle();
        Assert.Contains("Checks", Ui.Texts(w));
        w.GetVisualDescendants().OfType<TabControl>().First().SelectedIndex = 5;
        Ui.WaitUntil(() => Ui.Texts(w).Contains("ship"));
        Assert.Equal("Commands", s.State.ProjectTab);
        Assert.DoesNotContain("Checks", Ui.Texts(w));
        w.Close();
        Settle();
    }

    [AvaloniaFact]
    public void The_apps_dialog_ticks_the_starting_choice_keeps_one_on_and_returns_the_choice()
    {
        List<string>? got = null;
        var offered = new List<AppInfo> { new("claude-code", "Claude Code", "agent", null, true, null), new("codex-cli", "Codex CLI", "agent", null, true, null), new("cursor", "Cursor", "editor", null, true, null) };
        var w = Dialogs.ProjectAppsChoice(Path.Combine(_tmp, "demo"), true, offered, new HashSet<string> { "claude-code", "codex-cli" }, r => got = r);
        w.Show();
        Settle();
        var boxes = w.GetVisualDescendants().OfType<CheckBox>().ToList();
        Assert.Equal([true, true, false], boxes.Select(b => b.IsChecked == true));
        boxes[0].IsChecked = false;
        boxes[1].IsChecked = false;   // the last one on stays on
        Assert.True(boxes[1].IsChecked);
        boxes[2].IsChecked = true;
        Ui.Click(Ui.Button(w, "Add project"));
        Assert.Equal(["codex-cli", "cursor"], got);
    }

    [AvaloniaFact]
    public void Overview_shows_how_full_each_limit_is_and_opens_the_Instructions_tab()
    {
        var s = TwoApps();
        s.State.ProjectTab = "Overview";
        s.ProjectHealth = [];
        s.ProjectApps[s.Projects[0]] = ["claude-code"];
        s.ContextProjects.Clear();   // this run has not measured the files yet
        s.ContextUses = [new(s.Projects[0], "claude-code", s.Projects[0], 36_000, 40_000, "characters")];
        var (w, _) = Host(s);
        ProjectView? view = null;
        var x = new Ctx(s, w, _ => { }, () => { }) { Refresh = () => w.Content = view!.Build(s.Projects[0]), Limits = new LimitsService(() => s.Settings) };
        view = new ProjectView(x, _ => { }, _ => { });
        x.Refresh();
        Settle();
        Assert.Contains("Checking projects…", Ui.Texts(w));   // the last run's health is there, this run's sizes are not yet
        Assert.DoesNotContain(Ui.Texts(w), t => t.StartsWith("No instruction file here", StringComparison.Ordinal));
        s.ContextProjects.Add(s.Projects[0]);
        x.Refresh();
        Settle();
        Assert.Contains(Ui.Texts(w), t => t.EndsWith(": 36,000 of 40,000 characters (90%)", StringComparison.Ordinal));
        Ui.Click(w.GetVisualDescendants().OfType<Button>().First(b => Ui.Texts(b).Contains("Open Instructions")));
        Settle();
        Assert.Equal("Instructions", s.State.ProjectTab);
        w.Close();
        Settle();
    }
}
