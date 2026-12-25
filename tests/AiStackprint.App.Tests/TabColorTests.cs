// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Ui;

using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Threading;

using Xunit;

namespace AiStackprint.App.Tests;

public sealed class TabColorTests
{
    [AvaloniaFact]
    public void Unselected_tabs_are_drawn_in_the_muted_color()
    {
        var other = new TabItem { Header = "Two" };
        var w = new Window { Content = new TabControl { ItemsSource = new[] { new TabItem { Header = "One" }, other } } };
        w.Show();
        Dispatcher.UIThread.RunJobs();

        Assert.True(w.TryFindResource(W.Muted, w.ActualThemeVariant, out var muted));
        Assert.Equal(((ISolidColorBrush)muted!).Color, ((ISolidColorBrush)other.Foreground!).Color);
        w.Close();
    }
}
