// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using AiStackprint.Services;
using AiStackprint.Ui;

using Avalonia.Headless.XUnit;

namespace AiStackprint.App.Tests;

/// <summary>Your own tags: the Skills list with tagged rows, a skill's Tags editor, and Settings › Tags.</summary>
public sealed partial class ScreenshotTests
{
    [AvaloniaFact]
    public void Tags_on_lists_and_settings()
    {
        if (_out == null)
        {
            return;
        }

        var skills = Path.Combine(_tmp, ".claude", "skills");
        Item Skill(string name, string desc)
        {
            var file = Path.Combine(skills, name, "SKILL.md");
            Directory.CreateDirectory(Path.GetDirectoryName(file)!);
            File.WriteAllText(file, $"---\nname: {name}\ndescription: {desc}\n---\n\n# {name}\n");
            return new("Skill", name, desc, "Claude Code", "User", file) { App = "claude-code" };
        }

        var project = Directory.CreateDirectory(Path.Combine(_tmp, "code", "shop-api")).FullName;
        var items = new List<Item> { Skill("pdf", "Read and fill PDF forms"), Skill("release-notes", "Write release notes from merged PRs"), Skill("docx", "Edit Word documents") };
        var defs = AppCatalog.BuiltIn().Where(a => a.Id == "claude-code").ToList();
        var s = new AppState
        {
            Defs = defs,
            Apps = [.. defs.Select(d => new AppInfo(d.Id, d.Name, d.Category, d.Logo, true, null))],
            Items = items
        };
        s.Projects.Add(project);
        Tags.Set(s.Tags, Tags.Key(items[0]), "work", true);
        Tags.Set(s.Tags, Tags.Key(items[0]), "keep", true);
        Tags.Set(s.Tags, Tags.Key(items[1]), "work", true);
        Tags.Set(s.Tags, Tags.ProjectKey(project), "client", true);
        var x = new Ctx(s, new Avalonia.Controls.Window(), _ => { }, () => { }) { Limits = new LimitsService(() => s.Settings) };
        foreach (var theme in _themes)
        {
            Style(theme);
            var lib = new LibraryView(x, "Skill");
            var w = Open(lib.Build(), 1280, 900);
            Shot(w, $"page-skills-tags-{theme.ToLowerInvariant()}");
            x.Item = ItemBrowser.Key(items[0]);
            w.Content = lib.Build();
            Shot(w, $"page-skill-tags-detail-{theme.ToLowerInvariant()}");
            x.Item = null;
            w.Close();
            w = Open(new SettingsView(x).Build("Tags"), 1000, 500);
            Shot(w, $"page-settings-tags-{theme.ToLowerInvariant()}");
            w.Close();
        }
    }
}
