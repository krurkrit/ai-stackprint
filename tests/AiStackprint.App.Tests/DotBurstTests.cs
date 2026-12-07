// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Ui;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;

using Xunit;

namespace AiStackprint.App.Tests;

public sealed class DotBurstTests
{
    [AvaloniaFact]
    public void The_dots_of_a_spoke_are_on_one_line_and_grow_outward()
    {
        var burst = new DotBurst([(1, W.Accent, "a")], 1, "app");
        var w = new Window { Width = 400, Height = 400, Content = burst.View };
        w.Show();
        Dispatcher.UIThread.RunJobs();
        var dots = ((Panel)burst.View).Children.OfType<Canvas>().Single().Children.OfType<Ellipse>().ToList();
        var middle = new Point(burst.View.Width / 2, burst.View.Height / 2);

        Assert.Equal(40 * 7, dots.Count);
        foreach (var (spoke, n) in dots.Chunk(7).Select((c, n) => (c, n)))
        {
            var top = spoke[^1].Bounds.Center - middle;
            Assert.Equal(n * 9, (Math.Atan2(top.X, -top.Y) * 180 / Math.PI + 360) % 360, 6);   // clockwise from north
            var from = spoke.Select(d => d.Bounds.Center - middle).ToList();

            Assert.All(from, p => Assert.Equal(Math.Atan2(from[^1].Y, from[^1].X), Math.Atan2(p.Y, p.X), 6));
            Assert.All(spoke.Zip(spoke.Skip(1)), pair => Assert.True(pair.First.Bounds.Width < pair.Second.Bounds.Width));
        }
    }

    [AvaloniaFact]
    public void The_pointer_over_a_wedge_dims_the_others()
    {
        var burst = new DotBurst([(1, W.Accent, "a"), (1, W.Muted, "b")], 2, "apps");
        var w = new Window { Width = 400, Height = 400, Content = burst.View };
        w.Show();
        Dispatcher.UIThread.RunJobs();
        var wedges = ((Panel)burst.View).Children.OfType<Canvas>().ToList();
        var center = burst.View.TranslatePoint(new Point(burst.View.Bounds.Width / 2, burst.View.Bounds.Height / 2), w)!.Value;

        w.MouseMove(center + new Point(50, 0));   // right half: the first wedge

        Assert.Equal(1, wedges[0].Opacity);
        Assert.True(wedges[1].Opacity < 1);

        w.MouseMove(center);   // the middle: none

        Assert.All(wedges, c => Assert.Equal(1, c.Opacity));
    }
}
