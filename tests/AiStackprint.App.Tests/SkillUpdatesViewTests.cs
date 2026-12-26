// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using AiStackprint.Services;
using AiStackprint.Ui;

using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;

using Xunit;

namespace AiStackprint.App.Tests;

/// <summary>The Skills page's Source and Version columns and Update button: a cloned skill has its own result, a skill from a plugin follows the plugin.</summary>
public sealed class SkillUpdatesViewTests : IDisposable
{
    private const string Installed = "a1b2c3d4e5f60718293a4b5c6d7e8f9012345678", Newer = "e4f5a6b7c8d9e0f1a2b3c4d5e6f7a8b9c0d1e2f3";
    private readonly string _dir = Directory.CreateTempSubdirectory("skill-updates-").FullName;

    public void Dispose() => Directory.Delete(_dir, true);

    /// <summary>A skill folder that is a clone of github.com/acme/skills on main.</summary>
    private string Clone(string name)
    {
        var folder = Directory.CreateDirectory(Path.Combine(_dir, name)).FullName;
        File.WriteAllText(Path.Combine(folder, "SKILL.md"), "---\nname: " + name + "\n---\n");
        var heads = Directory.CreateDirectory(Path.Combine(folder, ".git", "refs", "heads")).FullName;
        File.WriteAllText(Path.Combine(folder, ".git", "HEAD"), "ref: refs/heads/main\n");
        File.WriteAllText(Path.Combine(heads, "main"), Installed + "\n");
        File.WriteAllText(Path.Combine(folder, ".git", "config"), "[remote \"origin\"]\n\turl = https://github.com/acme/skills.git\n");
        return folder;
    }

    private Window Open(bool checkOn)
    {
        var (deploy, review) = (Clone("deploy"), Clone("review"));
        var def = new AppDefinition { Id = "claude-code", Name = "Claude Code", PluginCommands = new() { Update = ["claude", "plugin", "update", "{plugin}"] } };
        var s = new AppState
        {
            Defs = [def],
            Apps = [new AppInfo("claude-code", "Claude Code", "agent", null, true, null)],
            Items =
            [
                new Item("Skill", "deploy", "", "Claude Code", "User", Path.Combine(deploy, "SKILL.md")) { App = "claude-code" },
                new Item("Skill", "review", "", "Claude Code", "User", Path.Combine(review, "SKILL.md")) { App = "claude-code" },
                new Item("Skill", "pdf-fill", "", "Claude Code", "User", Path.Combine(_dir, "plugin", "pdf-fill", "SKILL.md")) { App = "claude-code", Plugin = "pdf-tools@mk" },
                new Item("Skill", "notes", "", "Claude Code", "User", Path.Combine(_dir, "notes", "SKILL.md")) { App = "claude-code" },
                new Item("Plugin", "pdf-tools@mk", "PDFs", "Claude Code", "User", "/p/pdf-tools") { App = "claude-code", Scope = "user", Version = "2.1.0" },
            ],
            Updates = new(DateTime.UtcNow, new()
            {
                ["git"] = new(DateTime.UtcNow, true, Phrase.Raw("2 updates"),
                [
                    new("Skill", deploy, "deploy", "claude-code", Installed, Newer, UpdateStatus.Available, null, Phrase.Raw("git clone")) { Changes = 0 },
                    new("Skill", review, "review", "claude-code", Installed, Newer, UpdateStatus.Available, null, Phrase.Raw("git clone")) { Changes = 2 },
                ]),
                ["marketplace"] = new(DateTime.UtcNow, true, Phrase.Raw("1 update"), [new("Plugin", "pdf-tools@mk", "pdf-tools@mk", "claude-code", "2.1.0", "2.2.0", UpdateStatus.Available)])
            })
        };
        s.Settings.CheckItemUpdates = checkOn;
        var w = new Window { Width = 1600, Height = 800 };
        w.Content = new LibraryView(new Ctx(s, w, _ => { }, () => { }), "Skill").Build();
        w.Show();
        Dispatcher.UIThread.RunJobs();
        return w;
    }

    [AvaloniaFact]
    public void Each_skill_says_where_it_came_from_and_what_the_check_found()
    {
        var w = Open(true);
        Ui.WaitUntil(() => Ui.Texts(w).Contains("deploy"));
        var texts = Ui.Texts(w);

        Assert.Equal(2, texts.Count(t => t == "git clone · github.com/acme/skills · main"));
        Assert.Contains("plugin pdf-tools@mk 2.1.0", texts);
        Assert.Contains("none recorded", texts);
        Assert.Equal(2, texts.Count(t => t == "a1b2c3d → e4f5a6b"));
        Assert.Contains("2.1.0 → 2.2.0", texts);   // the skill from a plugin shows its plugin's update

        var updates = w.GetVisualDescendants().OfType<Button>().Where(b => Ui.Texts(b).Contains("Update")).ToList();
        Assert.Equal(3, updates.Count);
        Assert.Equal(2, updates.Count(b => b.IsEnabled));   // review has your own changes
        Assert.Contains(updates, b => !b.IsEnabled && ToolTip.GetTip(b) is "Cannot update: 2 files have your own changes.");
        w.Close();
    }

    [AvaloniaFact]
    public void With_the_check_off_there_is_no_Version_column_or_Update()
    {
        var w = Open(false);
        Ui.WaitUntil(() => Ui.Texts(w).Contains("deploy"));
        var texts = Ui.Texts(w);

        Assert.Contains("Source", texts);
        Assert.DoesNotContain("Version", texts);
        Assert.DoesNotContain("Update", Ui.ButtonTexts(w));
        w.Close();
    }
}
