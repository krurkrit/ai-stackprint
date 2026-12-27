// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Text;
using AiStackprint.Models;
using AiStackprint.Services;
using AiStackprint.Ui;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Xunit;

namespace AiStackprint.App.Tests;

/// <summary>Conversation: changed files, a Copy button on each step, an edit shown as a diff. Lines: a chip per level hides or shows those rows.</summary>
public sealed class LogFeatureTests
{
    private static IEnumerable<ReadOnlyMemory<byte>> Lines(params string[] lines) => lines.Select(l => (ReadOnlyMemory<byte>)Encoding.UTF8.GetBytes(l));

    [AvaloniaFact]
    public void A_session_that_edited_files_says_how_many_and_a_card_has_a_Copy_button()
    {
        var session = new ClaudeSessionParser().Parse(Lines(
            """{"type":"user","timestamp":"2026-11-11T04:59:00Z","message":{"role":"user","content":"fix it"}}""",
            """{"type":"assistant","timestamp":"2026-11-11T05:00:00Z","message":{"id":"m1","model":"m","content":[{"type":"text","text":"done"},{"type":"tool_use","id":"a","name":"Edit","input":{"file_path":"src/A.cs","old_string":"1","new_string":"2"}}]}}"""));
        var log = new ReadableLog(session, false);
        var w = Ui.Show(log.Root);
        Assert.Contains("1 file changed", Ui.Texts(w));
        var copies = w.GetVisualDescendants().OfType<Button>().Where(b => ToolTip.GetTip(b) as string == "Copy this step as Markdown").ToList();
        Assert.Equal(session.Entries.Count, copies.Count);
        w.Close();
    }

    [AvaloniaFact]
    public void Every_toggle_of_the_tool_bar_is_as_high_as_the_search_box()
    {
        using var home = new FakeHome();
        home.Write("logs/a.jsonl", """{"type":"user","timestamp":"2026-11-11T04:59:00Z","message":{"role":"user","content":"fix it"}}""" + "\n");
        var info = new FileInfo(Path.Combine(home.Root, "logs", "a.jsonl"));
        var w = new Window { Width = 1300, Height = 800 };
        w.Content = new LogViewer(new Ctx(new AppState(), w, _ => { }, () => { })).Build(new LogFile("demo", "Sessions", info.FullName, info.Length, info.LastWriteTime, null, "claude-session"), () => { });
        w.Show();
        Dispatcher.UIThread.RunJobs();
        var bar = w.GetVisualDescendants().OfType<WrapPanel>().SelectMany(p => p.GetVisualDescendants()).OfType<ToggleButton>().Where(b => b.IsEffectivelyVisible).Distinct().ToList();
        Assert.True(bar.Count >= 5);   // Aa, .*, and the three views
        Assert.All(bar, b => Assert.Equal(Theme.InputHeight, b.Bounds.Height, 1.0));
        w.Close();
    }

    [AvaloniaFact]
    public void Compact_shows_one_line_per_step()
    {
        var session = new ClaudeSessionParser().Parse(Lines(
            """{"type":"user","timestamp":"2026-11-11T04:59:00Z","message":{"role":"user","content":"fix it"}}""",
            """{"type":"assistant","timestamp":"2026-11-11T05:00:00Z","message":{"id":"m1","model":"m","content":[{"type":"text","text":"done"}]}}"""));
        var w = Ui.Show(new ReadableLog(session, false, true).Root);
        var texts = Ui.Texts(w);
        Assert.Equal(1, texts.Count(t => t == "You"));   // one line per step: who, then its text
        Assert.Contains("fix it", texts);
        Assert.Contains("done", texts);
        Assert.Equal(session.Entries.Count, w.GetVisualDescendants().OfType<Border>().Count(r => r.Cursor != null && r.MinHeight > Heights.LogRow - 1 && r.MinHeight < Heights.LogRow + 1));   // each line opens its card in a popup
        w.Close();
    }

    [AvaloniaFact]
    public void A_level_chip_hides_and_shows_the_lines_of_that_level()
    {
        var session = LineLogs.Parse(Lines(
            "2026-08-07 10:00:00 [info] started ok",
            "2026-08-07 10:00:01 [error] it broke",
            "2026-08-07 10:00:02 [info] went on"));
        var log = new ReadableLog(session, false);
        var w = Ui.Show(log.Root);
        bool Shown(string text) => w.GetVisualDescendants().OfType<TextBlock>().Any(t => t.Text == text && t.IsEffectivelyVisible);
        var chip = w.GetVisualDescendants().OfType<FilterChip>().First(b => Ui.Texts(b).Contains("Error 1"));
        Assert.Contains(w.GetVisualDescendants().OfType<FilterChip>(), b => Ui.Texts(b).Contains("Info 2"));
        Assert.True(Shown("it broke"));
        chip.On = false;
        Dispatcher.UIThread.RunJobs();
        Assert.False(Shown("it broke"));
        Assert.True(Shown("started ok"));
        chip.On = true;
        Dispatcher.UIThread.RunJobs();
        Assert.True(Shown("it broke"));
        w.Close();
    }

    private static string Line(int n, string who, string text, string? agent = null) =>
        who == "user"
            ? "{\"type\":\"user\",\"timestamp\":\"2026-11-11T05:00:" + n.ToString("00") + "Z\",\"message\":{\"role\":\"user\",\"content\":\"" + text + "\"}}"
            : "{\"type\":\"assistant\",\"timestamp\":\"2026-11-11T05:00:" + n.ToString("00") + "Z\"" + (agent == null ? "" : ",\"isSidechain\":true,\"agentId\":\"" + agent + "\"")
              + ",\"message\":{\"id\":\"m" + n + "\",\"model\":\"m\",\"content\":[{\"type\":\"text\",\"text\":\"" + text + "\"}]}}";

    private static Session WithAgents() => new ClaudeSessionParser().Parse(Lines(
        Line(1, "user", "Fix the login redirect loop"), Line(2, "assistant", "I will explore with an agent first."),
        Line(3, "assistant", "Agent 1: grep redirect", "a1"), Line(4, "assistant", "Agent 1: read middleware", "a1"), Line(5, "assistant", "Agent 1: found the old cookie", "a1"),
        Line(6, "assistant", "Run the tests and a review in parallel."),
        Line(7, "assistant", "Agent 2: npm test", "b2"), Line(8, "assistant", "Agent 3: read auth.ts", "c3"), Line(9, "assistant", "Agent 2: 2 tests failed", "b2"), Line(10, "assistant", "Agent 3: looks fine", "c3"), Line(11, "assistant", "Agent 2: edit the test", "b2"),
        Line(12, "assistant", "Both agents are back: tests pass."), Line(13, "user", "Thanks, ship it")));

    [AvaloniaFact]
    public void Sub_agents_branch_in_a_graph_over_the_steps()
    {
        var session = WithAgents();
        var log = new ReadableLog(session, false, true);
        var w = Ui.Show(log.Root);
        w.Height = 1500;
        Dispatcher.UIThread.RunJobs();
        var cells = w.GetVisualDescendants().OfType<AgentGraphCell>().ToList();
        Assert.Equal(session.Entries.Count, cells.Count);   // one graph cell per step
        var png = Path.Combine(Path.GetTempPath(), "stackprint-agent-graph.png");
#pragma warning disable CS0618 // Save(path) writes a PNG (as the screenshot tests do)
        Ui.SaveFrame(w, png);
#pragma warning restore CS0618
        w.Close();
    }

    [AvaloniaFact]
    public void A_sub_agent_card_is_named_where_its_run_begins_and_its_bar_has_the_branch_color()
    {
        var log = new ReadableLog(WithAgents(), false, false);
        var w = Ui.Show(log.Root);
        w.Height = 1500;
        Dispatcher.UIThread.RunJobs();

        var texts = Ui.Texts(w);
        Assert.Equal(1, texts.Count(t => t == "Agent 1"));   // three steps in a row: named once
        Assert.Equal(3, texts.Count(t => t == "Agent 2"));   // its steps take turns with Agent 3's
        var bars = w.GetVisualDescendants().OfType<Border>().Where(b => b.BorderThickness.Left > 0 && b.Margin.Left > 0 && b.BorderThickness.Top == 0).ToList();
        Assert.Equal(3, bars.Select(b => (b.BorderBrush as Avalonia.Media.ISolidColorBrush)?.Color).Distinct().Count());
        var png = Path.Combine(Path.GetTempPath(), "stackprint-agent-cards.png");
#pragma warning disable CS0618 // Save(path) writes a PNG (as the screenshot tests do)
        Ui.SaveFrame(w, png);
#pragma warning restore CS0618
        w.Close();
    }

    [AvaloniaFact]
    public void A_click_on_a_line_opens_the_full_step_in_a_popup()
    {
        var session = new ClaudeSessionParser().Parse(Lines(
            """{"type":"assistant","timestamp":"2026-11-11T05:00:00Z","message":{"id":"m1","model":"claude-opus-5-5","usage":{"input_tokens":10,"output_tokens":5},"content":[{"type":"text","text":"Some **bold** text"},{"type":"tool_use","id":"a","name":"Edit","input":{"file_path":"src/A.cs","old_string":"1","new_string":"2"}}]}}"""));
        var log = new ReadableLog(session, false, true);
        var w = Ui.Show(log.Root);
        var rows = w.GetVisualDescendants().OfType<Border>().Where(r => r.Cursor != null && r.MinHeight > Heights.LogRow - 1 && r.MinHeight < Heights.LogRow + 1).ToList();
        Assert.Equal(2, rows.Count);
        foreach (var row in rows)
        {
            var click = new Avalonia.Input.PointerReleasedEventArgs(row, new Avalonia.Input.Pointer(1, Avalonia.Input.PointerType.Mouse, true), w, new Point(5, 5),
                0, new Avalonia.Input.PointerPointProperties(Avalonia.Input.RawInputModifiers.None, Avalonia.Input.PointerUpdateKind.LeftButtonReleased), Avalonia.Input.KeyModifiers.None, Avalonia.Input.MouseButton.Left)
            {
                RoutedEvent = Avalonia.Input.InputElement.PointerReleasedEvent
            };
            row.RaiseEvent(click);
        }

        Dispatcher.UIThread.RunJobs();
        w.Close();

        var detail = new Window
        {
            Width = 680,
            Height = 420,
            Content = new Border { Child = new StackPanel { Children = { ReadableLog.DetailContent(new Border(), session.Entries[0]), ReadableLog.DetailContent(new Border(), session.Entries[1]) } } }
        };
        detail.Show();
        Dispatcher.UIThread.RunJobs();
        Assert.Contains(Ui.Texts(detail), t => t.Contains("bold", StringComparison.Ordinal));   // the Markdown is rendered
#pragma warning disable CS0618 // Save(path) writes a PNG (as the screenshot tests do)
        Ui.SaveFrame(detail, Path.Combine(Path.GetTempPath(), "stackprint-step-popup.png"));
#pragma warning restore CS0618
        detail.Close();
    }

    [AvaloniaFact]
    public void An_agent_chip_hides_and_shows_the_steps_of_that_agent()
    {
        var w = Ui.Show(new ReadableLog(WithAgents(), false, true).Root);
        bool Shown(string text) => w.GetVisualDescendants().OfType<TextBlock>().Any(t => t.Text == text && t.IsEffectivelyVisible);
        var chip = w.GetVisualDescendants().OfType<FilterChip>().First(b => Ui.Texts(b).Any(t => t.StartsWith("Agent 2", StringComparison.Ordinal)));
        Assert.True(Shown("Agent 2: npm test"));
        chip.On = false;
        Dispatcher.UIThread.RunJobs();
        Assert.False(Shown("Agent 2: npm test"));
        Assert.True(Shown("Agent 3: read auth.ts"));   // the others stay
        chip.On = true;
        Dispatcher.UIThread.RunJobs();
        Assert.True(Shown("Agent 2: npm test"));
        w.Close();
    }

    [AvaloniaFact]
    public void A_bookmarked_step_shows_a_mark_on_its_line_and_the_popup_has_the_controls()
    {
        using var home = new FakeHome();   // state.json goes to the made-up home
        var session = WithAgents();
        var state = new UiState();
        var marks = new StepContext(state, Path.Combine(home.Root, "a.jsonl"), true, _ => null);
        var w = Ui.Show(new ReadableLog(session, false, true, marks).Root);
        var first = session.Entries[0];
        Assert.Empty(state.Bookmarks);
        marks.Set(first, true, "check this");
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(first.Line, Assert.Single(state.Bookmarks).Line);
        Assert.True(File.Exists(StateStore.File));   // kept on this machine
        Assert.Equal("check this", marks.Get(first)!.Note);
#pragma warning disable CS0618 // Save(path) writes a PNG (as the screenshot tests do)
        Ui.SaveFrame(w, Path.Combine(Path.GetTempPath(), "stackprint-bookmark.png"));
#pragma warning restore CS0618

        var bar = ReadableLog.DetailContent(new Border(), first, marks);   // the popup: a Bookmark toggle and the note
        var host = new Window { Width = 700, Height = 300, Content = bar };
        host.Show();
        Dispatcher.UIThread.RunJobs();
        var star = host.GetVisualDescendants().OfType<ToggleButton>().First(b => b.Content as string == "Bookmark");
        Assert.True(star.IsChecked);
        star.IsChecked = false;   // un-star; the note stays
        Assert.False(marks.Get(first)!.Starred);
        Assert.Equal("check this", marks.Get(first)!.Note);
        host.Close();
        w.Close();
    }

    [AvaloniaFact]
    public void The_arrow_of_a_folded_step_is_not_under_its_Copy_and_Bookmark_buttons()
    {
        using var home = new FakeHome();
        var session = new ClaudeSessionParser().Parse(Lines(
            """{"type":"assistant","timestamp":"2026-11-11T05:00:00Z","message":{"id":"m1","model":"m","content":[{"type":"thinking","thinking":"first\nsecond"},{"type":"tool_use","id":"a","name":"Bash","input":{"command":"ls\npwd"}}]}}""",
            """{"type":"user","timestamp":"2026-11-11T05:00:01Z","message":{"role":"user","content":[{"type":"tool_result","tool_use_id":"a","content":"one\ntwo\nthree"}]}}"""));
        var marks = new StepContext(new UiState(), Path.Combine(home.Root, "a.jsonl"), true, _ => null);
        var w = Ui.Show(new ReadableLog(session, false, false, marks).Root);
        var actions = w.GetVisualDescendants().OfType<Button>()
            .Where(b => ToolTip.GetTip(b) is "Copy this step as Markdown" or "Bookmark this step").ToList();
        var folds = w.GetVisualDescendants().OfType<Expander>().ToList();
        Assert.Equal(3, folds.Count);   // thinking, the call and its result
        Assert.Equal(6, actions.Count);
        foreach (var x in folds)
        {
            var right = x.TranslatePoint(new Point(x.Bounds.Width, 0), w)?.X ?? 0;
            var left = actions.Min(b => b.TranslatePoint(default, w)?.X ?? 0);
            Assert.True(right <= left, $"the arrow ends at {right}, the buttons start at {left}");
            var arrow = x.GetVisualDescendants().OfType<ToggleButton>().First();
            var at = arrow.TranslatePoint(new Point(arrow.Bounds.Width - 12, arrow.Bounds.Height / 2), w) ?? default;   // the arrow, at the right end of the header
            w.MouseDown(at, MouseButton.Left);
            w.MouseUp(at, MouseButton.Left);
            Dispatcher.UIThread.RunJobs();
            Assert.True(x.IsExpanded);   // a real click there reaches the arrow, not a button laid over it
        }

        w.Close();
    }

    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void The_bookmark_button_of_a_step_turns_the_bookmark_on_and_off_in_both_views(bool compact)
    {
        using var home = new FakeHome();
        var session = WithAgents();
        var marks = new StepContext(new UiState(), Path.Combine(home.Root, "a.jsonl"), true, _ => null);
        var w = Ui.Show(new ReadableLog(session, false, compact, marks).Root);
        var first = session.Entries[0];
        var button = w.GetVisualDescendants().OfType<Button>().First(b => ToolTip.GetTip(b) as string == "Bookmark this step");
        Assert.Equal(0, button.Opacity);   // hidden until the step is hovered

        Ui.Click(button);
        Assert.True(marks.Get(first)!.Starred);
        Assert.Equal(1, button.Opacity);   // a bookmarked step shows it always
        Assert.Equal("Remove the bookmark", ToolTip.GetTip(button));

        Ui.Click(button);
        Assert.Null(marks.Get(first));
        Assert.Equal(0, button.Opacity);

        marks.Set(first, true, "from the popup");   // a change made elsewhere shows on the button
        Assert.Equal("from the popup", ToolTip.GetTip(button));
        Ui.Click(button);
        Assert.Equal("from the popup", marks.Get(first)!.Note);   // the bookmark is off, the note stays
        Assert.False(marks.Get(first)!.Starred);
        w.Close();
    }

    [AvaloniaFact]
    public void A_failed_tool_result_is_marked_in_both_views_and_counted_in_the_header()
    {
        var session = new ClaudeSessionParser().Parse(Lines(
            "{\"type\":\"assistant\",\"timestamp\":\"2026-11-11T05:00:00Z\",\"message\":{\"id\":\"m1\",\"model\":\"m\",\"content\":[{\"type\":\"tool_use\",\"id\":\"a\",\"name\":\"Bash\",\"input\":{\"command\":\"false\"}}]}}",
            "{\"type\":\"user\",\"timestamp\":\"2026-11-11T05:00:01Z\",\"message\":{\"role\":\"user\",\"content\":[{\"type\":\"tool_result\",\"tool_use_id\":\"a\",\"content\":\"boom\",\"is_error\":true}]}}"));
        foreach (var compact in new[] { false, true })
        {
            var w = Ui.Show(new ReadableLog(session, false, compact).Root);
            var texts = Ui.Texts(w);
            Assert.Contains("1 failed result", texts);
            Assert.Contains(texts, t => t.StartsWith("Failed · Bash", StringComparison.Ordinal));
            w.Close();
        }
    }

    [AvaloniaFact]
    public void A_long_session_builds_only_the_last_cards_and_more_as_you_scroll_up_without_moving_the_view()
    {
        var steps = Enumerable.Range(1, 120).Select(i => Line(i % 60, i % 2 == 0 ? "user" : "assistant", "step " + i));
        var log = new ReadableLog(new ClaudeSessionParser().Parse(Lines([.. steps])), true, false);
        var w = Ui.Show(log.Root);
        Dispatcher.UIThread.RunJobs();
        Dispatcher.UIThread.RunJobs();
        var cells = () => w.GetVisualDescendants().OfType<Button>().Count(b => ToolTip.GetTip(b) as string == "Copy this step as Markdown");   // one Copy button per built card
        Assert.Equal(ReadableLog.FirstCards, cells());   // 120 steps, only the last 20 are built
        var scroll = w.GetVisualDescendants().OfType<ScrollViewer>().First(s => s.Extent.Height > s.Viewport.Height);
        var first = log.Steps[log.Steps.Count - ReadableLog.FirstCards];   // the first step built
        double BuiltTop() => scroll.Extent.Height - scroll.Viewport.Height - (scroll.Content as StackPanel)!.Children.OfType<Panel>().Sum(p => p.Bounds.Height) / 2;
        scroll.Offset = new Avalonia.Vector(0, BuiltTop());   // scrolled up to the first step built
        Dispatcher.UIThread.RunJobs();
        Assert.True(cells() > ReadableLog.FirstCards);   // the next earlier steps were built
        Assert.InRange(log.Steps.IndexOf(log.StepAtTop()!), log.Steps.IndexOf(first) - 3, log.Steps.IndexOf(first));   // and what was at the top is still at the top of the view (give or take a card or two: jumping to the top builds several batches in a row)
        w.Close();
    }

    [AvaloniaFact]
    public void Steps_not_built_keep_their_room_and_dragging_the_scrollbar_there_builds_them()
    {
        var steps = Enumerable.Range(1, 600).Select(i => Line(i % 60, i % 2 == 0 ? "user" : "assistant", "step " + i));
        var log = new ReadableLog(new ClaudeSessionParser().Parse(Lines([.. steps])), true, true, null, null, new Paging(null, null));
        var w = Ui.Show(log.Root);
        Dispatcher.UIThread.RunJobs();
        Dispatcher.UIThread.RunJobs();
        var scroll = w.GetVisualDescendants().OfType<ScrollViewer>().First(s => s.Extent.Height > s.Viewport.Height);
        var extent = scroll.Extent.Height;
        Assert.True(extent > 500 * Heights.LogRow);   // room for all 600, not only the 60 built

        scroll.Offset = new Avalonia.Vector(0, extent / 2);
        Dispatcher.UIThread.RunJobs();
        Dispatcher.UIThread.RunJobs();

        Assert.InRange(log.Steps.IndexOf(log.StepAtTop()!), 250, 350);
        Assert.InRange(scroll.Extent.Height, extent * 0.9, extent * 1.1);
        Assert.InRange(scroll.Offset.Y, extent * 0.4, extent * 0.6);   // the thumb stays where it was put
        w.Close();
    }

    [AvaloniaFact]
    public void A_part_of_a_long_log_builds_only_the_steps_near_the_view_and_asks_for_the_part_before_near_its_top()
    {
        var steps = Enumerable.Range(1, 600).Select(i => Line(i % 60, i % 2 == 0 ? "user" : "assistant", "step " + i));
        var session = new ClaudeSessionParser().Parse(Lines([.. steps]));
        var asked = 0;
        var log = new ReadableLog(session, true, true, null, null, new Paging(() => asked++, null));
        var w = Ui.Show(log.Root);
        Dispatcher.UIThread.RunJobs();
        Dispatcher.UIThread.RunJobs();
        int Rows() => Ui.Texts(w).Count(t => t.StartsWith("step ", StringComparison.Ordinal));
        Assert.Equal(600, log.Steps.Count);   // a part of a log keeps all its steps (no cap of 400)
        Assert.Equal(ReadableLog.FirstLines, Rows());   // but builds only the last ones
        var scroll = w.GetVisualDescendants().OfType<ScrollViewer>().First(s => s.Extent.Height > s.Viewport.Height);
        for (var i = 0; i < 200 && asked == 0; i++)
        {
            scroll.Offset = new Avalonia.Vector(0, Math.Max(0, scroll.Offset.Y - 400));   // up, again and again
            Dispatcher.UIThread.RunJobs();
        }

        Assert.Equal(1, asked);   // in the first quarter of the steps: the part before is asked for, once
        Assert.InRange(Rows(), ReadableLog.FirstLines, 5 * ReadableLog.FirstLines);   // the steps far below were dropped
        var top = log.TopAnchor();
        Assert.NotNull(top);
        var again = new ReadableLog(session, true, true, null, null, new Paging(null, null), top);   // the part that replaces it: the same step at the top
        w.Content = again.Root;
        Dispatcher.UIThread.RunJobs();
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(top.Line, again.StepAtTop()?.Line);
        w.Close();
    }

    [AvaloniaFact]
    public void A_session_without_agents_has_no_graph_and_no_legend()
    {
        var steps = new List<string> { Line(1, "user", "prompt"), Line(2, "assistant", "step") };
        steps.Add("{\"type\":\"user\",\"timestamp\":\"2026-11-11T05:01:00Z\",\"message\":{\"role\":\"user\",\"content\":[{\"type\":\"tool_result\",\"tool_use_id\":\"a\",\"content\":\"boom\",\"is_error\":true}]}}");
        var log = new ReadableLog(new ClaudeSessionParser().Parse(Lines([.. steps])), false, true);
        var w = Ui.Show(log.Root);
        Dispatcher.UIThread.RunJobs();
        Assert.Empty(w.GetVisualDescendants().OfType<AgentGraphCell>());   // only the main agent: nothing to draw
        Assert.Empty(w.GetVisualDescendants().OfType<FilterChip>());   // no agents: nothing to show or hide
#pragma warning disable CS0618 // Save(path) writes a PNG (as the screenshot tests do)
        Ui.SaveFrame(w, Path.Combine(Path.GetTempPath(), "stackprint-graph-main.png"));
#pragma warning restore CS0618
        w.Close();
    }

    [AvaloniaFact]
    public void The_popup_links_a_step_to_its_model_and_file_and_a_click_goes_there()
    {
        var edit = new LogEntry("tool", "src/A.cs", null, false, "Edit", ".diff", "--- src/A.cs\n+++ src/A.cs\n@@\n-1\n+2\n")
        {
            Usage = new(DateTime.Now, "claude-opus-5-5", "", 10, 5, 0, 0, 0, false)
        };
        var went = new List<string>();
        var context = new StepContext(new UiState(), "a.jsonl", false, r => ($"{r.Kind} · {r.Value}", () => went.Add(r.Kind + ":" + r.Value)));
        var host = new Window { Width = 700, Height = 500, Content = ReadableLog.DetailContent(new Border(), edit, context) };
        host.Show();
        Dispatcher.UIThread.RunJobs();
        Assert.DoesNotContain(host.GetVisualDescendants().OfType<ToggleButton>(), b => b.Content as string == "Bookmark");   // a file shown cut to its end: no Bookmark control, but the links stay
        var buttons = host.GetVisualDescendants().OfType<Button>().ToList();
        var model = buttons.First(b => Ui.Texts(b).Contains("model · claude-opus-5-5"));
        var file = buttons.First(b => Ui.Texts(b).Contains("file · src/A.cs"));
        Ui.Click(model);
        Ui.Click(file);
        Assert.Equal(["model:claude-opus-5-5", "file:src/A.cs"], went);
        host.Close();
    }
}
