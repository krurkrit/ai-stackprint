// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using AiStackprint.Services;
using AiStackprint.Ui;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;

using Xunit;

namespace AiStackprint.App.Tests;

public sealed class PageHeadTests
{
    private static double TitleY(Control right)
    {
        var head = W.Head();
        if (right != null)
        {
            DockPanel.SetDock(right, Dock.Right);
            head.Children.Add(right);
        }

        head.Children.Add(W.H1("Title"));
        var w = new Window
        {
            Width = 800,
            Height = 300,
            Content = W.Page(head)
        };
        w.Show();
        Dispatcher.UIThread.RunJobs();
        return w.GetVisualDescendants().OfType<TextBlock>().First(t => t.Text == "Title").TranslatePoint(default, w)!.Value.Y;
    }

    [AvaloniaFact]
    public void The_page_title_sits_at_the_same_height_with_a_button_with_pills_or_with_nothing_at_the_right()
    {
        var withButton = TitleY(W.Btn("Add", () => { }, true, "add"));
        var withPills = TitleY(W.Pills([("All 3", ""), ("Some 1", "s")], "", _ => { }));
        var withNothing = TitleY(new Panel());
        Assert.InRange(withPills - withButton, -1, 1);
        Assert.InRange(withNothing - withButton, -1, 1);
    }

    [AvaloniaFact]
    public void Chart_colors_follow_the_rank_the_largest_in_color_1()
    {
        Assert.Equal([W.ChartKey(2), W.ChartKey(1), W.ChartKey(3)], W.RankKeys([5, 40, 2]));
        Assert.Equal([W.ChartKey(1), W.ChartKey(2)], W.RankKeys([7, 7]));   // a tie keeps its order
        var gray = SettingsStore.Defaults();
        gray.ChartColors.Mode = Models.ChartColors.Gray;   // with "Other in gray", past the palette's eight
        Theme.Appearance(Application.Current!, gray);
        try
        {
            var many = W.RankKeys([.. Enumerable.Range(0, 10).Select(i => (double)(10 - i))]);
            Assert.Equal(8, many.Count(k => k != W.Muted));   // past the last color: "Other"
            Assert.Equal(W.Muted, many[^1]);
        }
        finally
        {
            Theme.Appearance(Application.Current!, SettingsStore.Defaults());
        }
    }
}
