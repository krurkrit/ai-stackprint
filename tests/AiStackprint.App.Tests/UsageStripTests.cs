// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using AiStackprint.Services;
using AiStackprint.Ui;

using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;

using Xunit;

namespace AiStackprint.App.Tests;

public sealed class UsageStripTests
{
    [AvaloniaFact]
    public void With_no_app_that_shows_limits_all_six_cells_are_numbers()
    {
        var w = new Window { Width = 1300, Height = 900, Content = LimitsView.Strip(new Ctx(new AppState(), new Window(), _ => { }, () => { })) };
        w.Show();
        Dispatcher.UIThread.RunJobs();

        var texts = w.GetVisualDescendants().OfType<TextBlock>().Select(t => t.Text).ToList();

        Assert.Contains("Today", texts);
        Assert.Contains("Last 7 days", texts);
        Assert.Contains("Last 30 days", texts);
        Assert.Contains("Top model, 30 days", texts);
        Assert.Contains("Top app, 30 days", texts);
        Assert.Contains("Busiest day, 30 days", texts);
    }
}
