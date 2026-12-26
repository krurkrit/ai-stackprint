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

/// <summary>The Projects page: a row per project, the most expensive first, with its branch, use and warnings.</summary>
public sealed class ProjectsViewTests : IDisposable
{
    private readonly string _dir = Directory.CreateTempSubdirectory("projects-ui-").FullName;

    public void Dispose() => Directory.Delete(_dir, true);

    private string Project(string name, string? branch)
    {
        var path = Directory.CreateDirectory(Path.Combine(_dir, "work", name)).FullName;
        if (branch != null)
        {
            Directory.CreateDirectory(Path.Combine(path, ".git"));
            File.WriteAllText(Path.Combine(path, ".git", "HEAD"), $"ref: refs/heads/{branch}\n");
        }

        return path;
    }

    private void Session(string name, string project, int daysAgo)
    {
        var at = DateTime.Now.AddDays(-daysAgo).AddMinutes(-5);
        var file = Path.Combine(Directory.CreateDirectory(Path.Combine(_dir, "logs")).FullName, name + ".jsonl");
        File.WriteAllText(file, LinesCardTests.Session(at, project));
        File.SetLastWriteTime(file, at);
    }

    [AvaloniaFact]
    public void Lists_every_project_by_cost_with_branch_use_and_warnings()
    {
        string shop = Project("shop", "main"), notes = Project("notes", null), old = Project("old", "drafts"), gone = Path.Combine(_dir, "work", "gone");
        Session("a", shop, 0);
        Session("b", shop, 1);
        Session("c", notes, 2);
        Session("d", old, 60);
        var s = new AppState
        {
            Defs = [new AppDefinition { Id = "demo", Name = "Demo App", Logs = { new LogSource { Path = Path.Combine(_dir, "logs"), Pattern = "*.jsonl", Format = "claude-session" } } }],
            Apps = [new AppInfo("demo", "Demo App", "agent", null, true, null)],
            ProjectHealth = [new("Projects", "shop", "demo", new Finding(Phrase.Raw("broken link"), true)) { Project = shop }, new("Projects", "shop", "other", new Finding(Phrase.Raw("not its app"), true)) { Project = shop }]
        };
        foreach (var p in new[] { gone, notes, old, shop })
        {
            s.Projects.Add(p);
            s.ProjectApps[p] = ["demo"];
        }

        string? went = null;
        var w = new Window { Width = 1280, Height = 900 };
        ProjectsView? view = null;
        var x = new Ctx(s, w, v => went = v, () => w.Content = view!.Build()) { Limits = new LimitsService(() => s.Settings) };
        view = new ProjectsView(x);
        w.Content = view.Build();
        w.Show();
        Ui.WaitUntil(() => Ui.Texts(w).Contains("shop"));

        var texts = Ui.Texts(w).ToList();
        Assert.Equal(["shop", "notes", "gone", "old"], texts.Where(t => t is "shop" or "notes" or "gone" or "old"));
        Assert.Contains("main", texts);
        Assert.Contains("no git", texts);
        Assert.Contains("folder not found", texts);
        Assert.Contains("2.4K", texts);   // two sessions of 1,200
        Assert.Contains("1 warning", texts);
        Assert.Contains("No warnings", texts);

        Ui.ClickText(w, "90 days");
        Assert.Equal(["shop", "notes", "old", "gone"], Ui.Texts(w).Where(t => t is "shop" or "notes" or "gone" or "old"));

        Ui.ClickText(w, "notes");
        Assert.Equal("Project:" + notes, went);
        w.Close();
    }

    [AvaloniaFact]
    public void Find_projects_ticks_nothing_at_first_and_never_adds_a_hidden_folder()
    {
        var now = DateTime.Now;
        List<FoundProject> found = [new("/w/billing", ["demo"], 14, now, false), new("/w/landing", ["demo"], 6, now, false), new("/w/billing/src", ["demo"], 2, now, true)];
        List<FoundProject>? got = null;
        var w = Dialogs.FindProjectsChoice(_ => found, _ => "Demo App", r => got = r);
        w.Show();
        Ui.WaitUntil(() => Ui.Texts(w).Contains("landing"));
        List<CheckBox> Boxes() => [.. w.GetVisualDescendants().OfType<CheckBox>()];
        Assert.Equal(3, Boxes().Count);   // two folders and the "Show folders with one session" box
        Assert.All(Boxes(), b => Assert.False(b.IsChecked));
        Assert.False(Ui.Button(w, "Add projects").IsEnabled);

        Boxes()[0].IsChecked = true;
        Boxes()[2].IsChecked = true;
        Ui.WaitUntil(() => Ui.Texts(w).Contains("src"));
        Boxes()[2].IsChecked = true;
        Assert.True(Ui.Button(w, "Add 2 projects").IsEnabled);
        Boxes()[3].IsChecked = false;   // hides src: no longer ticked
        Ui.WaitUntil(() => !Ui.Texts(w).Contains("src"));
        Ui.Click(Ui.Button(w, "Add 1 project"));
        Assert.Equal(["/w/billing"], got!.Select(f => f.Path));
    }

    [AvaloniaFact]
    public void Says_what_to_do_when_there_is_no_project()
    {
        var s = new AppState();
        var w = new Window { Width = 1000, Height = 600 };
        w.Content = new ProjectsView(new Ctx(s, w, _ => { }, () => { })).Build();
        w.Show();
        Assert.Contains(Ui.Texts(w), t => t.StartsWith("No project yet", StringComparison.Ordinal));
        w.Close();
    }
}
