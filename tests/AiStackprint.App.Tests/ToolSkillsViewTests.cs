// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using AiStackprint.Services;
using AiStackprint.Ui;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;

using Xunit;

namespace AiStackprint.App.Tests;

/// <summary>Skills installed by a skills tool on the Skills page and on a skill's own page, and the host switch that asks again.</summary>
public sealed class ToolSkillsViewTests
{
    private const string Hash = "b59f27300000000000000000000000000000000f", Newer = "e4f5a6b7c8d9e0f1a2b3c4d5e6f7a8b9c0d1e2f3";
    private static readonly string? _out = Environment.GetEnvironmentVariable("STACKPRINT_SHOTS");

    private static AppState State(FakeHome home)
    {
        static string Entry(string name, string source, string type) => $$"""
            "{{name}}": { "source": "{{source}}", "sourceType": "{{type}}", "skillPath": "skills/{{name}}/SKILL.md", "skillFolderHash": "{{Hash}}", "installedAt": "2026-09-22T00:00:00Z", "updatedAt": "2099-10-19T00:00:00Z" }
            """;
        home.Write(".agents/.skill-lock.json", $$"""{ "version": 3, "skills": { {{Entry("computer-use", "acme/agent-skills", "github")}}, {{Entry("notes", "me/notes", "github")}}, {{Entry("house-rules", "git.example.org/team", "git")}} } }""");
        var names = new[] { "computer-use", "notes", "house-rules", "plain" };
        string Folder(string name) => Path.Combine(home.Root, ".agents", "skills", name);
        foreach (var n in names)
        {
            home.Write($".agents/skills/{n}/SKILL.md", $"---\nname: {n}\ndescription: A skill\n---\nText.\n");
        }

        UpdateItem Found(string name, string? latest, string status, string? why, int changes) => new("Skill", Folder(name), name, "agents", Hash, latest, status, why == null ? null : Phrase.Raw(why)) { Changes = changes, Via = ToolSkillUpdates.Tool };
        var s = new AppState
        {
            Defs = [new AppDefinition { Id = "agents", Name = "Shared agents" }],
            Apps = [new("agents", "Shared agents", "shared", null, true, null)],
            Items = [.. names.Select(n => new Item("Skill", n, "A skill", "Shared agents", "User", Path.Combine(Folder(n), "SKILL.md")) { App = "agents" })],
            Updates = new(DateTime.UtcNow, new()
            {
                ["skills-tool"] = new(DateTime.UtcNow, true, Phrase.Raw("2 updates"),
                [
                    Found("computer-use", Newer, UpdateStatus.Available, null, 0), Found("notes", Newer, UpdateStatus.Available, null, 1), Found("house-rules", null, UpdateStatus.Unknown, "only GitHub is asked", 0)
                ])
            })
        };
        s.Settings.CheckItemUpdates = true;
        return s;
    }

    private static void Shot(Window w, string name)
    {
        if (_out != null)
        {
            Directory.CreateDirectory(_out);
            Ui.SaveFrame(w, Path.Combine(_out, name + ".png"));
        }
    }

    [AvaloniaFact]
    public void The_Skills_page_names_the_source_and_updates_only_an_unchanged_skill()
    {
        using var home = new FakeHome();
        var s = State(home);
        var w = new Window { Width = 1600, Height = 700 };
        w.Content = new LibraryView(new Ctx(s, w, _ => { }, () => { }), "Skill").Build();
        w.Show();
        Ui.WaitUntil(() => Ui.Texts(w).Contains("computer-use"));

        var texts = Ui.Texts(w);
        Assert.Contains("skills tool · acme/agent-skills", texts);
        Assert.Contains("skills tool · git.example.org/team", texts);
        Assert.Contains("none recorded", texts);
        Assert.Equal(2, texts.Count(t => t == "b59f273 → e4f5a6b"));
        var updates = w.GetVisualDescendants().OfType<Button>().Where(b => Ui.Texts(b).Contains("Update")).ToList();
        Assert.Equal([true, false], updates.Select(b => b.IsEnabled).OrderDescending());
        Assert.Contains(updates, b => ToolTip.GetTip(b) is "Cannot update: changed on this computer since it was installed.");
        Assert.All(updates, b => Assert.True(b.Bounds.Width > 60 && b.TranslatePoint(new(b.Bounds.Width, 0), w)!.Value.X < w.Width, "the button shows whole"));
        Assert.All(updates, b => Assert.True(((Control)b.Parent!).Bounds.Width >= b.Bounds.Width + 96, "with room for the icon buttons"));
        Assert.Contains("Changed on this computer since it was installed", texts);
        Assert.Contains("Cannot check: only GitHub is asked", texts);
        Shot(w, "skills-tool-page");
        w.Close();
    }

    [AvaloniaFact]
    public void The_skills_own_page_says_where_it_came_from_and_offers_the_update()
    {
        using var home = new FakeHome();
        var s = State(home);
        var w = new Window { Width = 1280, Height = 900 };
        w.Content = new LibraryView(new Ctx(s, w, _ => { }, () => { }) { Item = ItemBrowser.Key(s.Items[0]) }, "Skill").Build();
        w.Show();
        Ui.WaitUntil(() => Ui.Texts(w).Contains("skills/computer-use"));

        Assert.Contains("Update", Ui.ButtonTexts(w));
        Assert.Contains("Recorded in", Ui.Texts(w));
        Ui.WaitUntil(() => Ui.Texts(w).Contains("none"));   // your changes, compared in the background
        Shot(w, "skills-tool-detail");
        w.Close();
    }

    [AvaloniaFact]
    public void GitHub_allowed_for_clones_only_is_off_and_says_that_it_asks_again()
    {
        using var home = new FakeHome();
        var s = State(home);
        s.Settings.UpdateHosts = [GitSkillUpdates.ApiHost];
        var w = Ui.Show(UpdateView.ItemSettings(new Ctx(s, new Window(), _ => { }, () => { })));

        Assert.Contains("asks again", Ui.Texts(w));
        Assert.Contains("Skills cloned from GitHub; Skills installed by a skills tool", Ui.Texts(w));
        Shot(w, "skills-tool-settings");
        w.Close();
    }
}
