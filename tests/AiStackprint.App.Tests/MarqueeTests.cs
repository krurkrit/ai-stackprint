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
}
