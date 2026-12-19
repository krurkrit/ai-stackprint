// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Ui;

using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;

using Xunit;

namespace AiStackprint.App.Tests;

/// <summary>The whole window on a made-up home folder: it scans, shows every page from the side menu, and answers keys and the title bar.</summary>
public sealed class MainWindowTests : IDisposable
{
    private readonly FakeHome _home = new();

    public void Dispose()
    {
        _home.Dispose();
        Toast.Host = null;
    }

    private static bool Busy(Window w) => w.GetVisualDescendants().Any(v => v.Classes.Contains(Ui.BusyClass) && v.IsEffectivelyVisible);

    private static void Settle(Window w)
    {
        var idle = DateTime.MaxValue;
        Ui.WaitUntil(() =>
        {
            if (Busy(w)) { idle = DateTime.MaxValue; }
            else if (idle == DateTime.MaxValue) { idle = DateTime.UtcNow; }
            return DateTime.UtcNow - idle > TimeSpan.FromMilliseconds(400);
        }, 20000);
    }

    private static Window Open()
    {
        var w = new MainWindow();
        w.Show();
        Settle(w);
        return w;
    }

    private static Button Nav(Window w, string label) =>
        w.GetVisualDescendants().OfType<Button>().First(b => b.GetVisualDescendants().OfType<TextBlock>().Any(t => t.Text == label || (t.Text?.StartsWith(label + " ·", StringComparison.Ordinal) ?? false)));

    private static Button Tip(Window w, string tip) =>
        w.GetVisualDescendants().OfType<Button>().First(b => ToolTip.GetTip(b) is string s && s.StartsWith(tip, StringComparison.Ordinal));

    [AvaloniaFact]
    public void The_window_scans_the_made_up_home_and_every_page_opens_from_the_side_menu()
    {
        var w = Open();
        var seen = Ui.Texts(w);
        Assert.Contains("Dashboard", seen);
        foreach (var (label, title) in new[]
        {
            ("Apps", "Apps"), ("Plugins", "Plugins"), ("Skills", "Skills"), ("Commands", "Commands"), ("Agents", "Agents"), ("Servers", "Servers"), ("Hooks", "Hooks"), ("Permissions", "Permissions"),
            ("Usage", "Usage"), ("Models", "Models"), ("Logs", "Logs"), ("Health", "Health"), ("Settings", "Appearance"), ("Back to app", "Health"), ("Dashboard", "Dashboard"),
        })
        {
            Ui.Click(Nav(w, label));
            Settle(w);
            Assert.Contains(title, Ui.Texts(w));
        }

        Assert.Contains(Ui.Texts(w), t => t.Contains("pdf-tools", StringComparison.Ordinal) || t == "Dashboard");
        w.Close();
    }

    [AvaloniaFact]
    public void History_is_a_settings_page_not_in_the_main_menu()
    {
        var w = Open();
        Assert.DoesNotContain("History", Ui.Texts(w));

        Ui.Click(Nav(w, "Settings"));
        Settle(w);
        Ui.Click(Nav(w, "History"));
        Settle(w);
        Assert.Contains(Ui.Texts(w), t => t.StartsWith("Nothing yet.", StringComparison.Ordinal));   // the History page, in Settings
        Assert.Contains("Back to app", Ui.Texts(w));

        Ui.Click(Nav(w, "Back to app"));
        Settle(w);
        Assert.Contains("Dashboard", Ui.Texts(w));
        w.Close();
    }

    [AvaloniaFact]
    public void The_menu_has_square_entries_collapsed_and_its_scroll_bar_at_the_edge_beside_them()
    {
        var w = Open();
        w.Height = 500;   // short: the menu scrolls
        Ui.Click(Tip(w, "Collapse menu"));
        Dispatcher.UIThread.RunJobs();
        w.UpdateLayout();

        var entries = w.GetVisualDescendants().OfType<Button>().Where(b => Math.Abs(b.MinHeight - Sizes.NavItem) < 0.5 && b.IsEffectivelyVisible).ToList();
        Assert.NotEmpty(entries);
        Assert.All(entries, b => Assert.Equal(b.Bounds.Height, b.Bounds.Width, 0.5));
        var list = entries.First(b => ToolTip.GetTip(b) as string == "Dashboard").FindAncestorOfType<ScrollViewer>()!;
        Assert.True(list.Extent.Height > list.Viewport.Height);   // it scrolls, with its bar
        Assert.All(entries.Where(b => b.FindAncestorOfType<ScrollViewer>() == list), b =>
            Assert.True(Avalonia.VisualExtensions.TranslatePoint(b, new Avalonia.Point(b.Bounds.Width, 0), list)?.X <= list.Bounds.Width - Sizes.ScrollGutter + 0.5, "the bar's strip is clear of the entries"));

        Ui.Click(Tip(w, "Expand menu"));
        Dispatcher.UIThread.RunJobs();
        w.UpdateLayout();
        var open = w.GetVisualDescendants().OfType<Button>().First(b => Math.Abs(b.MinHeight - Sizes.NavItem) < 0.5 && b.IsEffectivelyVisible && b.FindAncestorOfType<ScrollViewer>() != null);
        var openList = open.FindAncestorOfType<ScrollViewer>()!;
        Assert.True(Avalonia.VisualExtensions.TranslatePoint(open, new Avalonia.Point(open.Bounds.Width, 0), openList)?.X <= openList.Bounds.Width - Sizes.ScrollGutter + 0.5);   // open too
        w.Close();
    }

    [AvaloniaFact]
    public void The_next_start_shows_the_last_scan_at_once_and_checks_it_after()
    {
        var first = Open();
        var shown = Ui.Texts(first).Count;
        first.Close();
        Assert.True(File.Exists(Services.ScanSnapshot.File));

        var w = new MainWindow();
        w.Show();
        Ui.WaitUntil(() => Ui.Texts(w).Contains("Checking for changes…"));   // the dashboard with the saved scan, the Changes card waiting for the check
        Assert.Contains("Dashboard", Ui.Texts(w));
        Settle(w);
        Assert.DoesNotContain("Checking for changes…", Ui.Texts(w));
        Assert.Contains("Nothing was added, removed or edited.", Ui.Texts(w));
        Assert.Equal(shown, Ui.Texts(w).Count);   // the check found the same scan: the page is as before
        w.Close();
    }

    [AvaloniaFact]
    public void Keys_and_the_title_bar_work_the_menu_the_palette_rescan_and_history()
    {
        var w = Open();
        w.KeyPress(Key.K, RawInputModifiers.Control, PhysicalKey.K, "k");
        Dispatcher.UIThread.RunJobs();
        var box = w.GetVisualDescendants().OfType<TextBox>().FirstOrDefault(t => t.IsEffectivelyVisible);
        Assert.NotNull(box);
        box.Text = "skill";
        Dispatcher.UIThread.RunJobs();
        w.KeyPress(Key.Down, RawInputModifiers.None, PhysicalKey.ArrowDown, null);
        w.KeyPress(Key.Enter, RawInputModifiers.None, PhysicalKey.Enter, null);
        Settle(w);

        w.KeyPress(Key.Left, RawInputModifiers.Alt, PhysicalKey.ArrowLeft, null);   // back
        w.KeyPress(Key.Right, RawInputModifiers.Alt, PhysicalKey.ArrowRight, null);   // forward
        w.KeyPress(Key.F5, RawInputModifiers.None, PhysicalKey.F5, null);   // rescan
        Settle(w);

        Ui.Click(Tip(w, "Collapse menu"));
        Ui.Click(Tip(w, "Expand menu"));
        Ui.Click(Tip(w, "Rescan"));
        Settle(w);
        w.KeyPress(Key.Escape, RawInputModifiers.None, PhysicalKey.Escape, null);
        w.Close();
    }

    private static void Palette(Window w, string query)
    {
        w.KeyPress(Key.K, RawInputModifiers.Control, PhysicalKey.K, "k");
        Dispatcher.UIThread.RunJobs();
        w.GetVisualDescendants().OfType<TextBox>().First(t => t.IsEffectivelyVisible && t.PlaceholderText?.StartsWith("Go to", StringComparison.Ordinal) == true).Text = query;
        Dispatcher.UIThread.RunJobs();
        w.KeyPress(Key.Enter, RawInputModifiers.None, PhysicalKey.Enter, null);
        Settle(w);
    }

    /// <summary>Clicks a button by its text, a tab or a toggle; a button this page does not have is skipped.</summary>
    private static void Press(Window w, params string[] texts)
    {
        foreach (var text in texts)
        {
            if (w.GetVisualDescendants().OfType<Button>().FirstOrDefault(b => b.IsEffectivelyVisible && (b.Content as string == text || b.GetVisualDescendants().OfType<TextBlock>().Any(t => t.Text == text))) is { } b)
            {
                Ui.Click(b);
                Settle(w);
            }
        }
    }

    [AvaloniaFact]
    public void An_app_page_a_log_a_skill_and_a_project_answer_their_buttons()
    {
        var w = Open();
        Ui.Click(Nav(w, "Apps"));
        Settle(w);
        Ui.ClickText(w, "Claude Code");
        Settle(w);
        Assert.DoesNotContain("Open usage", Ui.ButtonTexts(w));   // the app page has no usage: it is on Usage › Claude Code
        Ui.Click(Nav(w, "Usage"));
        Settle(w);
        Ui.WaitUntil(() => Ui.Texts(w).Contains("By app"));
        Ui.ClickText(w, "Claude Code", Ui.Texts(w).Count(t => t == "Claude Code") - 1);   // the By app row, after the chart legend
        Settle(w);
        Assert.Contains("Recent use", Ui.Texts(w));
        Press(w, "7 days", "30 days", "All", "Cost", "Tokens");

        Ui.Click(Nav(w, "Logs"));
        Settle(w);
        Ui.WaitUntil(() => Ui.Texts(w).Any(t => t.EndsWith("· session.jsonl", StringComparison.Ordinal)));
        Ui.ClickText(w, t => t.EndsWith("· session.jsonl", StringComparison.Ordinal));
        Settle(w);
        Assert.Contains("Hi there", Ui.Texts(w));
        Press(w, "Raw", "Readable", "Aa", ".*", "Follow newest");
        if (Ui.Texts(w).Contains("Read")) { Ui.ClickText(w, "Read"); }
        Settle(w);
        w.GetVisualDescendants().OfType<TextBox>().First(t => t.IsEffectivelyVisible && t.PlaceholderText?.StartsWith("Search this file", StringComparison.Ordinal) == true).Text = "Hello";
        Settle(w);
        Press(w, "7 days", "30 days", "All");

        Palette(w, "pdf-tools");
        Assert.Contains("PDF tools", Ui.Texts(w));
        TabControl Tabs() => w.GetVisualDescendants().OfType<TabControl>().First(t => t.Items.OfType<TabItem>().Any(i => i.Header as string == "Files"));
        Assert.Equal(0, Tabs().SelectedIndex);   // Content | Files are tabs, not pills
        Tabs().SelectedIndex = 1;
        Settle(w);
        Assert.Equal(1, Tabs().SelectedIndex);
        Assert.Contains("SKILL.md", Ui.Texts(w));   // the Files tab lists the folder
        Tabs().SelectedIndex = 0;
        Settle(w);
        Assert.Equal(0, Tabs().SelectedIndex);
        Press(w, "Source", "Content");

        Palette(w, "demo");
        Ui.WaitUntil(() => ProjectTabs(w) != null);
        ProjectTabs(w)!.SelectedIndex = 1;   // Instructions
        Ui.WaitUntil(() => Ui.Texts(w).Contains("Loaded into context"));
        if (w.GetVisualDescendants().OfType<TabControl>().FirstOrDefault(t => t.Items.OfType<TabItem>().Any(i => i.Header as string == "By file")) is { } views)
        {
            views.SelectedIndex = 1;   // By app | By file are tabs, not pills
            Settle(w);
            views.SelectedIndex = 0;
            Settle(w);
        }
        w.Close();
    }

    [AvaloniaFact]
    public void The_view_switch_has_Raw_Conversation_and_Compact_and_each_shows_the_session()
    {
        var w = Open();
        Ui.Click(Nav(w, "Logs"));
        Settle(w);
        Ui.WaitUntil(() => Ui.Texts(w).Any(t => t.EndsWith("· session.jsonl", StringComparison.Ordinal)));
        Ui.ClickText(w, t => t.EndsWith("· session.jsonl", StringComparison.Ordinal));
        Settle(w);
        ToggleButton Mode(string name) => w.GetVisualDescendants().OfType<ToggleButton>().First(b => b.Content as string == name);
        Assert.Contains("Hi there", Ui.Texts(w));   // Conversation (cards) is the default
        Mode("Compact").IsChecked = true;
        Settle(w);
        Assert.Contains("Hi there", Ui.Texts(w));   // one line per step
        Assert.True(Mode("Compact").IsChecked);
        Mode("Raw").IsChecked = true;
        Settle(w);
        Assert.DoesNotContain("Hi there", Ui.Texts(w));   // the file as written is code, not text blocks
        Mode("Conversation").IsChecked = true;
        Settle(w);
        Assert.Contains("Hi there", Ui.Texts(w));
        w.Close();
    }

    [AvaloniaFact]
    public void A_long_session_shows_steps_sub_agents_results_and_answers_a_search()
    {
        var w = Open();
        Ui.Click(Nav(w, "Logs"));
        Settle(w);
        Ui.WaitUntil(() => Ui.Texts(w).Any(t => t.EndsWith("· session2.jsonl", StringComparison.Ordinal)));
        Ui.ClickText(w, t => t.EndsWith("· session2.jsonl", StringComparison.Ordinal));
        Settle(w);
        Assert.Contains("All done.", Ui.Texts(w));
        Assert.Contains(Ui.Texts(w), t => t.Contains("sub-agent", StringComparison.OrdinalIgnoreCase));

        Press(w, "Result · Bash · Passed 12 tests", "Result · Read · public class Parser", "Result · Grep · line 1 of a long result", "Read", "Task", "Grep");
        if (Ui.Texts(w).FirstOrDefault(t => t.StartsWith("Thinking", StringComparison.Ordinal)) is { } thinking)
        {
            Ui.ClickText(w, thinking);
        }

        var box = w.GetVisualDescendants().OfType<TextBox>().First(t => t.IsEffectivelyVisible && t.PlaceholderText?.StartsWith("Search this file", StringComparison.Ordinal) == true);
        box.Text = "Parse";
        Settle(w);
        w.KeyPress(Key.Enter, RawInputModifiers.None, PhysicalKey.Enter, null);
        w.KeyPress(Key.F3, RawInputModifiers.None, PhysicalKey.F3, null);
        Settle(w);
        Press(w, ".*", "Aa", "Raw");
        box.Text = "line [0-9]+";
        Settle(w);
        Press(w, "Readable", ".*", "Aa");
        box.Text = "";
        Settle(w);
        Press(w, "7 days", "30 days", "All");
        w.Close();
    }

    private static TabControl? ProjectTabs(Window w) =>
        w.GetVisualDescendants().OfType<TabControl>().FirstOrDefault(t => t.Items.OfType<TabItem>().Any(i => i.Header as string == "Instructions"));
}
