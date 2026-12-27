// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Ui;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using AvaloniaEdit;
using Xunit;

namespace AiStackprint.App.Tests;

/// <summary>The raw log view: the last line scrolls up to the middle of the view, not to its bottom edge.</summary>
public sealed class CodeViewScrollTests
{
    [AvaloniaFact]
    public void The_last_line_is_in_the_middle_of_the_view()
    {
        var view = new CodeView("a.log") { ScrollPastEnd = true, Height = 400 };
        view.Text = string.Join('\n', Enumerable.Range(1, 300).Select(i => $"line {i}")) + "\n";
        var w = Ui.Show(view);
        Dispatcher.UIThread.RunJobs();
        view.ScrollToEnd();
        Dispatcher.UIThread.RunJobs();
        var editor = view.GetVisualDescendants().OfType<TextEditor>().First();
        var text = editor.TextArea.TextView;
        var line = text.GetVisualLine(300);
        Assert.NotNull(line);
        var y = line.VisualTop - text.ScrollOffset.Y;
        Assert.InRange(y, text.Bounds.Height * .25, text.Bounds.Height * .75);
        w.Close();
    }

    [AvaloniaFact]
    public void The_line_in_the_middle_of_the_view_is_known()
    {
        var view = new CodeView("a.log") { ScrollPastEnd = true, Height = 400 };
        view.Text = string.Join('\n', Enumerable.Range(1, 300).Select(i => $"line {i}")) + "\n";
        var w = Ui.Show(view);
        Dispatcher.UIThread.RunJobs();
        view.ScrollToEnd();
        Dispatcher.UIThread.RunJobs();
        Assert.InRange(view.CenterLine(), 295, 301);   // the last line is in the middle
        view.Reveal(120, 0);
        Dispatcher.UIThread.RunJobs();
        Assert.InRange(view.CenterLine(), 115, 125);
        w.Close();
    }

    /// <summary>A cut-off code block whose too-wide line is the last one it shows: the room for the sideways bar hides that line. The room came and went in every layout pass, and the app ended.</summary>
    [AvaloniaFact]
    public void A_wide_line_at_the_edge_of_a_cut_off_block_does_not_lay_out_forever()
    {
        for (var height = 200; height < 220; height++)
        {
            for (var wide = 6; wide < 14; wide++)
            {
                var text = string.Join('\n', Enumerable.Range(0, 40).Select(i => i == wide ? new string('x', 900) : "line " + i));
                var view = new CodeView(".json", lineNumbers: false, compact: true) { Text = text, MaxHeight = height };
                var w = new Window { Width = 500, Height = 600, Content = new StackPanel { Children = { view } } };
                var passes = 0;
                view.LayoutUpdated += (_, _) => passes++;
                w.Show();
                Dispatcher.UIThread.RunJobs();
                Assert.InRange(passes, 1, 20);
                w.Close();
            }
        }
    }
}
