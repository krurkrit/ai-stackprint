// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using AiStackprint.Ui;

using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;

using Xunit;

namespace AiStackprint.App.Tests;

/// <summary>A clicked skill, plugin, command or agent opens as its own page, and going back finds the list as it was left.</summary>
public sealed class ItemPageTests : IDisposable
{
    private readonly FakeHome _home = new();

    public ItemPageTests()
    {
        for (var i = 0; i < 40; i++)
        {
            _home.Write($".claude/skills/zeta-{i:00}/SKILL.md", $"---\nname: zeta-{i:00}\ndescription: Number {i}\n---\n# Zeta {i}\n");
        }
    }

    public void Dispose()
    {
        _home.Dispose();
        Toast.Host = null;
    }

    private static void Settle(Window w)
    {
        var idle = DateTime.MaxValue;
        Ui.WaitUntil(() =>
        {
            if (w.GetVisualDescendants().Any(v => v.Classes.Contains(Ui.BusyClass) && v.IsEffectivelyVisible)) { idle = DateTime.MaxValue; }
            else if (idle == DateTime.MaxValue) { idle = DateTime.UtcNow; }
            return DateTime.UtcNow - idle > TimeSpan.FromMilliseconds(400);
        }, 20000);
    }

    private static Window Open(string page)
    {
        var w = new MainWindow();
        w.Show();
        Settle(w);
        Ui.Click(w.GetVisualDescendants().OfType<Button>().First(b => b.GetVisualDescendants().OfType<TextBlock>().Any(t => t.Text == page)));
        Settle(w);
        return w;
    }

    private static void Tab(Window w, string name)
    {
        var tabs = w.GetVisualDescendants().OfType<TabControl>().First(t => t.Items.OfType<TabItem>().Any(i => i.Header as string == name));
        tabs.SelectedIndex = tabs.Items.OfType<TabItem>().Select(i => i.Header as string).ToList().IndexOf(name);
        Settle(w);
        if (Environment.GetEnvironmentVariable("STACKPRINT_SHOTS") is { } to)
        {
            Directory.CreateDirectory(to);
            Avalonia.Headless.AvaloniaHeadlessPlatform.ForceRenderTimerTick();
#pragma warning disable CS0618 // as in ScreenshotTests: the options overload has no public encoder class
            Ui.SaveFrame(w, Path.Combine(to, $"item-page-{name.ToLowerInvariant()}.png"));
#pragma warning restore CS0618
        }
    }

    private static ScrollViewer List(Window w) =>
        w.GetVisualDescendants().OfType<ScrollViewer>().Where(s => s.IsEffectivelyVisible).OrderByDescending(s => s.Extent.Height).First();

    [AvaloniaFact]
    public void A_skill_opens_as_a_page_and_the_title_goes_back_to_where_the_list_was()
    {
        var w = Open("Skills");
        List(w).Offset = new(0, 500);
        Settle(w);
        var shown = Ui.Texts(w).First(t => t.StartsWith("zeta-1", StringComparison.Ordinal));
        var list = List(w);
        Ui.ClickText(w, shown);
        Settle(w);
        var at = list.Offset.Y;   // where the list was when it was left (the click may scroll the row fully into view first)
        Assert.True(at > 0);
        Assert.Contains("Path", Ui.Texts(w));   // the Details tab opens first
        Assert.DoesNotContain("Files", Ui.Texts(w));
        Tab(w, "Content");
        Assert.Contains("Files", Ui.Texts(w));
        Assert.Single(Ui.Buttons(w, "Remove"));
        Assert.DoesNotContain(Ui.Texts(w), t => t.Contains("Shown: ", StringComparison.Ordinal));   // the list is not behind it

        // a click in the middle of the title's "Skills" (the side menu's comes first in the window)
        var title = w.GetVisualDescendants().OfType<TextBlock>().Where(t => t.Text == "Skills").ElementAt(1);
        Avalonia.Headless.AvaloniaHeadlessPlatform.ForceRenderTimerTick();
        Dispatcher.UIThread.RunJobs();
        var middle = Avalonia.VisualExtensions.TranslatePoint(title, new Avalonia.Point(title.Bounds.Width / 2, title.Bounds.Height / 2), w)!.Value;
        Avalonia.Headless.HeadlessWindowExtensions.MouseDown(w, middle, Avalonia.Input.MouseButton.Left);
        Avalonia.Headless.HeadlessWindowExtensions.MouseUp(w, middle, Avalonia.Input.MouseButton.Left);
        Settle(w);
        Assert.Contains(Ui.Texts(w), t => t.Contains("Shown: ", StringComparison.Ordinal));
        Assert.Equal(at, List(w).Offset.Y, 1.0);
        w.Close();
    }

    [AvaloniaFact]
    public void A_file_in_the_list_shows_beside_it_and_an_image_in_Markdown_is_drawn()
    {
        _home.Write(".claude/skills/art/SKILL.md", "---\nname: art\ndescription: Art\n---\n<img src=\"logo.png\" alt=\"Logo\">\n");
        _home.Write(".claude/skills/art/notes.md", "# Second file\n");
        File.WriteAllBytes(Path.Combine(_home.Root, ".claude", "skills", "art", "logo.png"), Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAMAAAABgCAIAAADEouq+AAAAw0lEQVR42u3SMQ0AAAgEsVeHMDQhEA8sLE2q4HKpHjiLBBgIA2EgDAQGwkAYCAOBgTAQBsJAYCAMhIEwEBgIA2EgDISBwEAYCANhIDAQBsJAGAgMhIEwEAYCA2EgDISBMBAYCANhIAwEBsJAGAgDgYEwEAbCQGAgDISBMBAYCANhIAyEgcBAGAgDYSAwEAbCQBgIDISBMBAGAgNhIAyEgTAQGAgDYSAMBAbCQBgIA4GBMBAGwkBgIAyEgTAQBgID8TPQAoxf5jfzcRdzAAAAAElFTkSuQmCC"));

        var w = Open("Skills");
        Ui.ClickText(w, "art");
        Settle(w);
        Tab(w, "Content");
        Assert.Single(w.GetVisualDescendants().OfType<Image>(), i => ToolTip.GetTip(i) as string == "Logo");

        Ui.ClickText(w, "notes.md");
        Settle(w);
        Assert.Contains("Second file", Ui.Texts(w));
        w.Close();
    }

    [AvaloniaFact]
    public void A_folder_in_the_file_list_shows_its_files_when_clicked()
    {
        _home.Write(".claude/skills/art/SKILL.md", "---\nname: art\ndescription: Art\n---\n# Art\n");
        _home.Write(".claude/skills/art/refs/deep/more.md", "# Deep file\n");

        var w = Open("Skills");
        Ui.ClickText(w, "art");
        Settle(w);
        Tab(w, "Content");
        Assert.DoesNotContain("deep", Ui.Texts(w));

        Ui.ClickText(w, "refs");
        Settle(w);
        Ui.ClickText(w, "deep");
        Settle(w);
        Ui.ClickText(w, "more.md");
        Settle(w);
        Assert.Contains("Deep file", Ui.Texts(w));
        Tab(w, "Details");
        Tab(w, "Content");   // saves a picture of the open folders
        w.Close();
    }

    [AvaloniaFact]
    public void The_file_list_stays_in_view_while_a_long_file_scrolls()
    {
        _home.Write(".claude/skills/art/SKILL.md", "---\nname: art\ndescription: Art\n---\n" + string.Join("\n\n", Enumerable.Range(0, 200).Select(i => $"Line {i}")));

        var w = Open("Skills");
        Ui.ClickText(w, "art");
        Settle(w);
        Tab(w, "Content");
        var page = List(w);
        page.Offset = new(0, 1500);
        Settle(w);

        var files = w.GetVisualDescendants().OfType<TextBlock>().First(t => t.Text == "Files");
        var y = Avalonia.VisualExtensions.TranslatePoint(files, default, page)!.Value.Y;
        Assert.InRange(y, 0, page.Viewport.Height);
        w.Close();
    }

    [AvaloniaTheory]
    [InlineData("Commands", "/ship")]
    [InlineData("Agents", "reviewer")]
    public void A_command_or_agent_page_has_no_file_list(string page, string name)
    {
        var w = Open(page);
        Ui.ClickText(w, t => t == name || "/" + t == name, 0);
        Settle(w);

        Tab(w, "Content");
        Assert.DoesNotContain("Files", Ui.Texts(w));
        w.Close();
    }

    [AvaloniaFact]
    public void An_item_that_is_gone_says_so()
    {
        var s = new AppState();
        var x = new Ctx(s, new Window(), _ => { }, () => { }) { Item = ItemBrowser.Key(new Item("Skill", "old", "", "Claude Code", "User", "old/SKILL.md")) };

        var w = Ui.Show(new LibraryView(x, "Skill").Build());
        Dispatcher.UIThread.RunJobs();

        Assert.Contains("This skill is no longer here.", Ui.Texts(w));
        w.Close();
    }

    [AvaloniaFact]
    public void A_heading_link_scrolls_and_web_images_stay_unloaded_until_allowed()
    {
        var filler = string.Join("\n\n", Enumerable.Range(0, 60).Select(n => $"Line {n}"));
        _home.Write(".claude/skills/web/SKILL.md", $"---\nname: web\ndescription: Web\n---\n[Jump](#the-end)\n\n![Badge](https://img.example.org/b.png)\n\n{filler}\n\n## The end\n");
        var w = Open("Skills");
        Ui.ClickText(w, "web");
        Settle(w);
        Tab(w, "Content");

        Assert.Single(Ui.Buttons(w, "Load web images"));
        var texts = w.GetVisualDescendants().OfType<SelectableTextBlock>().ToList();
        Assert.Contains(texts, t => t.Inlines?.Text == "Badge");   // the image's text stands in for it
        var jump = texts.First(t => t.Inlines?.Text == "Jump");
        var viewers = jump.GetVisualAncestors().OfType<ScrollViewer>().ToList();   // the page scrolls as one, around the file's own viewer
        Avalonia.Headless.AvaloniaHeadlessPlatform.ForceRenderTimerTick();
        Dispatcher.UIThread.RunJobs();
        var at = Avalonia.VisualExtensions.TranslatePoint(jump, new Avalonia.Point(4, jump.Bounds.Height / 2), w)!.Value;
        Avalonia.Headless.HeadlessWindowExtensions.MouseDown(w, at, Avalonia.Input.MouseButton.Left);
        Avalonia.Headless.HeadlessWindowExtensions.MouseUp(w, at, Avalonia.Input.MouseButton.Left);
        Settle(w);

        Assert.Contains(viewers, v => v.Offset.Y > 0);
        w.Close();
    }
}
