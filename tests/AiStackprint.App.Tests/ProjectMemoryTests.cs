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

/// <summary>A project's Memory tab: the notes, the chosen one beside them, and links between them.</summary>
public sealed class ProjectMemoryTests
{
    internal static void WriteNotes(FakeHome home, string project)
    {
        var folder = Directory.CreateDirectory(ClaudeMemory.Folder(project, home.Root)).FullName;
        File.WriteAllText(Path.Combine(folder, "MEMORY.md"), "# Index\n\n- [Commit on main](commit-on-main.md)\n- [Test database](test-database.md)\n");
        File.WriteAllText(Path.Combine(folder, "commit-on-main.md"), "---\nname: commit-on-main\ndescription: Commit straight to main until v1\nmetadata:\n  type: feedback\n---\n\nCommit straight to main; no feature branch.\n\n**Why:** one developer.\n");
        File.WriteAllText(Path.Combine(folder, "test-database.md"), "---\nname: test-database\ndescription: Tests use the local Postgres\nmetadata:\n  type: project\n---\n\nIntegration tests use the local Postgres.\n");
        File.SetLastWriteTime(Path.Combine(folder, "test-database.md"), DateTime.Now.AddDays(-3));
    }

    [AvaloniaFact]
    public void The_tab_lists_the_notes_and_shows_the_chosen_one()
    {
        using var home = new FakeHome();
        WriteNotes(home, home.Project);
        var s = new AppState { Defs = [new AppDefinition { Id = "claude-code", Name = "Claude Code" }], Apps = [new AppInfo("claude-code", "Claude Code", "agent", null, true, null)] };
        s.Projects.Add(home.Project);
        s.ProjectApps[home.Project] = ["claude-code"];
        s.State.ProjectTab = "Memory";
        var w = new Window { Width = 1200, Height = 900 };
        var view = new ProjectView(new Ctx(s, w, _ => { }, () => { }) { Limits = new LimitsService(() => s.Settings) }, _ => { }, _ => { });
        w.Content = view.Build(home.Project);
        w.Show();
        Ui.WaitUntil(() => Ui.Texts(w).Contains("commit-on-main.md") && Ui.Texts(w).Contains("Index"));
        var texts = Ui.Texts(w);
        Assert.Contains(w.GetVisualDescendants().OfType<TabItem>(), t => t.Header as string == "Memory · 3");
        Assert.Contains("feedback", texts);
        Assert.Contains("Commit straight to main until v1 · 10 lines", texts);
        Assert.Contains(texts, t => t.StartsWith("Index: 4 of its 4 lines are loaded at launch", StringComparison.Ordinal));

        Ui.ClickText(w, "commit-on-main.md");
        Ui.WaitUntil(() => Ui.Texts(w).Any(t => t.Contains("no feature branch", StringComparison.Ordinal)));

        w.Content = view.Build(home.Project);   // the chosen note is kept
        Ui.WaitUntil(() => Ui.Texts(w).Any(t => t.Contains("no feature branch", StringComparison.Ordinal)));

        s.ProjectApps[home.Project] = ["codex-cli"];
        w.Content = view.Build(home.Project);
        Assert.DoesNotContain(w.GetVisualDescendants().OfType<TabItem>(), t => (t.Header as string)?.StartsWith("Memory", StringComparison.Ordinal) == true);
        w.Close();
    }
}
