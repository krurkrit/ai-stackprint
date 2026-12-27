// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Ui;

using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;

using Xunit;

namespace AiStackprint.App.Tests;

public class MarqueeTests
{
    private static Window Show(string value)
    {
        var bar = new FilterBar<string>(() => "", () => { }, () => { });
        bar.Add("From", [], v => [v]);
        var content = bar.Build(new TextBox());
        string[] items = [value, "b"];
        bar.Apply(items, items);
        var w = new Window { Width = 600, Height = 400, Content = content };
        w.Show();
        w.UpdateLayout();
        return w;
    }

    [AvaloniaTheory]
    [InlineData(1, 0)]
    [InlineData(100, 1)]
    public void Only_a_list_wider_than_half_the_page_runs(int words, int marquees)
    {
        var off = Motion.Disabled;
        Motion.Disabled = false;
        try
        {
            var w = Show(string.Join(' ', Enumerable.Repeat("source", words)));
            Assert.Equal(marquees, w.GetVisualDescendants().OfType<Marquee>().Count());
            w.Close();
        }
        finally
        {
            Motion.Disabled = off;
        }
    }

    /// <summary>In a table cell the text runs only when the column is too narrow for it.</summary>
    [AvaloniaTheory]
    [InlineData("AI Stackprint contributors", false)]
    [InlineData("AI Stackprint contributors, Somchai, Somsri, Müller, Dubois, Rossi, Tanaka", true)]
    public void A_text_that_fits_stands_still(string names, bool runs)
    {
        var m = new Marquee(() => W.Txt(names, TextSize.TableCell));
        var w = new Window { Width = 220, Height = 60, Content = m };
        w.Show();
        w.UpdateLayout();
        for (var i = 0; i < 10; i++)
        {
            Avalonia.Headless.AvaloniaHeadlessPlatform.ForceRenderTimerTick();
            Avalonia.Threading.Dispatcher.UIThread.RunJobs();
            Thread.Sleep(5);
        }

        Assert.Equal(runs, m.Offset > 0);
        Assert.Equal(runs ? 1 : 0, m.Children[1].Opacity);
        w.Close();
    }

    [AvaloniaTheory]
    [InlineData(1100)]
    [InlineData(1300)]
    [InlineData(1900)]
    public void A_running_list_fills_its_line_and_keeps_the_other_parts_on_it(int width)
    {
        var off = Motion.Disabled;
        Motion.Disabled = false;
        try
        {
            var bar = new FilterBar<(string App, string From)>(() => "", () => { }, () => { });
            bar.Add("App", [], v => [v.App]);
            bar.Add("From", [], v => [v.From]);
            var content = bar.Build(new TextBox());
            var items = Enumerable.Range(0, 60).Select(i => ("App" + (i % 4), "plugin-source-name-" + i)).ToArray();
            bar.Apply(items, items);
            var w = new Window { Width = width, Height = 500, Content = content };
            w.Show();
            w.UpdateLayout();
            var parts = w.GetVisualDescendants().OfType<WrapPanel>().First(p => p.Children.Count > 1 && p.Children.All(c => c is DockPanel)).Children;
            Assert.All(parts, p => Assert.Equal(0, p.Bounds.Y));   // one line: "Shown" is not pushed down
            Assert.True(parts[^1].Bounds.Right > width * .9, "the list took the free room");
            w.Close();
        }
        finally
        {
            Motion.Disabled = off;
        }
    }
}
