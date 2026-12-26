// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using AiStackprint.Services;
using AiStackprint.Ui;

using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;

using Xunit;

namespace AiStackprint.App.Tests;

public sealed class PluginUpdatesViewTests
{
    private static Window Open(bool checkOn)
    {
        var def = new AppDefinition { Id = "claude-code", Name = "Claude Code", PluginCommands = new() { Update = ["claude", "plugin", "update", "{plugin}"] } };
        var s = new AppState
        {
            Defs = [def],
            Apps = [new AppInfo("claude-code", "Claude Code", "agent", null, true, null)],
            Items =
            [
                new Item("Plugin", "git-helper@mk", "Git tools", "Claude Code", "User", "/p/git-helper") { App = "claude-code", Scope = "user", Version = "1.2.0" },
                new Item("Plugin", "pdf-tools@mk", "PDFs", "Claude Code", "User", "/p/pdf-tools") { App = "claude-code", Scope = "user", Version = "2.1.0" },
                new Item("Plugin", "mine@local", "Mine", "Claude Code", "User", "/p/mine") { App = "claude-code", Scope = "user", Version = "0.1.0" },
            ],
            Updates = new(DateTime.UtcNow, new()
            {
                ["marketplace"] = new(DateTime.UtcNow, true, Phrase.Raw("1 update"),
                [
                    new("Plugin", "git-helper@mk", "git-helper@mk", "claude-code", "1.2.0", "1.3.0", UpdateStatus.Available),
                    new("Plugin", "pdf-tools@mk", "pdf-tools@mk", "claude-code", "2.1.0", "2.1.0", UpdateStatus.UpToDate),
                    new("Plugin", "mine@local", "mine@local", "claude-code", "0.1.0", null, UpdateStatus.Unknown, Phrase.Raw("no marketplace of this name is set up")),
                ])
            })
        };
        s.Settings.CheckItemUpdates = checkOn;
        var w = new Window { Width = 1500, Height = 800 };
        w.Content = new LibraryView(new Ctx(s, w, _ => { }, () => { }), "Plugin").Build();
        w.Show();
        Dispatcher.UIThread.RunJobs();
        return w;
    }

    [AvaloniaFact]
    public void A_plugin_with_a_newer_version_shows_the_change_and_an_Update_button()
    {
        var w = Open(true);
        Ui.WaitUntil(() => Ui.Texts(w).Contains("git-helper@mk"));
        var texts = Ui.Texts(w);

        Assert.Contains("1.2.0 → 1.3.0", texts);
        Assert.Contains("2.1.0", texts);                          // up to date: just the version
        Assert.Single(Ui.ButtonTexts(w), t => t == "Update");     // only the plugin with a newer one
        w.Close();
    }

    [AvaloniaFact]
    public void With_the_check_off_the_plugins_page_looks_as_before()
    {
        var w = Open(false);
        Ui.WaitUntil(() => Ui.Texts(w).Contains("git-helper@mk"));

        Assert.DoesNotContain("1.2.0 → 1.3.0", Ui.Texts(w));
        Assert.DoesNotContain("Update", Ui.ButtonTexts(w));
        w.Close();
    }
}
