// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using AiStackprint.Services;
using AiStackprint.Ui;

using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.Threading;

using Xunit;

namespace AiStackprint.App.Tests;

/// <summary>Your own tags in the lists: labels under the name, the Tag filter, search, the right-click menu and Settings › Tags.</summary>
public sealed class TagsUiTests
{
    private static readonly McpServer _fs = new("fs-server", "npx -y fs@1.0.0", "/u/.claude.json", null, false) { Apps = ["claude-code"] };
    private static readonly McpServer _db = new("db-server", "uvx db@2", "/u/.claude.json", null, false) { Apps = ["claude-code"] };
    private static readonly Item _pdf = new("Skill", "pdf", "Read PDF files", "Claude Code", "User", "/u/.claude/skills/pdf/SKILL.md") { App = "claude-code" };
    private static readonly Item _docx = new("Skill", "docx", "Word files", "Claude Code", "User", "/u/.claude/skills/docx/SKILL.md") { App = "claude-code" };

    private static AppState State()
    {
        var s = new AppState
        {
            Defs = [new AppDefinition { Id = "claude-code", Name = "Claude Code" }],
            Mcp = [_fs, _db],
            Items = [_pdf, _docx]
        };
        Tags.Set(s.Tags, Tags.Key(_fs), "work", true);
        Tags.Set(s.Tags, Tags.Key(_pdf), "work", true);
        Tags.Set(s.Tags, Tags.Key(_pdf), "keep", true);
        return s;
    }

    private static (Window W, Ctx X) Servers(AppState s)
    {
        var w = new Window { Width = 1200, Height = 800 };
        McpView? view = null;
        var x = new Ctx(s, w, _ => { }, () => { }) { Refresh = () => w.Content = view!.Build() };
        view = new McpView(x);
        w.Content = view.Build();
        w.Show();
        Dispatcher.UIThread.RunJobs();
        return (w, x);
    }

    [AvaloniaFact]
    public void A_tagged_server_shows_its_label_and_the_Tag_filter_and_search_find_it()
    {
        var (w, _) = Servers(State());
        Assert.Contains("work", Ui.Texts(w));

        Ui.FilterOnly(w, "Tag", Tags.NoTag);
        Assert.Contains("db-server", Ui.Texts(w));
        Assert.DoesNotContain("fs-server", Ui.Texts(w));

        Ui.FilterOnly(w, "Tag", "work");
        Assert.Contains("fs-server", Ui.Texts(w));
        Assert.DoesNotContain("db-server", Ui.Texts(w));
    }

    [AvaloniaFact]
    public void The_right_click_menu_ticks_your_tags_and_a_click_takes_one_off_and_saves()
    {
        var s = State();
        var (w, x) = Servers(s);
        Assert.StartsWith(TestHome.Root, TagStore.File, StringComparison.OrdinalIgnoreCase);   // never your real tags.json
        var changed = 0;
        var menu = TagUi.Menu(x, Tags.Key(_fs), () => changed++);
        var sub = (MenuItem)menu.Items[0]!;
        Assert.Equal("Tags", sub.Header);
        var items = sub.Items.OfType<MenuItem>().ToList();
        Assert.Equal(["keep", "work", "New tag…"], items.Select(i => (string)i.Header!));
        Assert.False(items[0].IsChecked);
        Assert.True(items[1].IsChecked);

        items[1].RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        Assert.Equal(1, changed);
        Assert.Empty(Tags.Of(s.Tags, Tags.Key(_fs)));
        Assert.Empty(Tags.Of(TagStore.Load(), Tags.Key(_fs)));   // saved (in the test home)
        w.Close();
    }

    [AvaloniaFact]
    public void Skills_show_their_tags_and_search_finds_a_tag()
    {
        var s = State();
        var w = new Window { Width = 1300, Height = 800 };
        w.Content = new LibraryView(new Ctx(s, w, _ => { }, () => { }), "Skill").Build();
        w.Show();
        Dispatcher.UIThread.RunJobs();
        var texts = Ui.Texts(w);
        Assert.Contains("keep", texts);
        Assert.Contains("Tag", Ui.ButtonTexts(w).Concat(texts));

        Ui.FilterOnly(w, "Tag", "keep");
        Assert.Contains("pdf", Ui.Texts(w));
        Assert.DoesNotContain("docx", Ui.Texts(w));
    }

    [AvaloniaFact]
    public void Settings_Tags_lists_each_tag_with_what_it_is_used_on()
    {
        var s = State();
        var w = Ui.Show(TagsSection.Build(new Ctx(s, new Window(), _ => { }, () => { })));
        var texts = Ui.Texts(w);
        Assert.Contains("Tags · 2", texts);
        Assert.Contains("1 skill, 1 server", texts);
        Assert.Contains("1 skill", texts);

        var empty = Ui.Show(TagsSection.Build(new Ctx(new AppState(), new Window(), _ => { }, () => { })));
        Assert.Contains(Ui.Texts(empty), t => t.StartsWith("No tags yet.", StringComparison.Ordinal));
    }
}
