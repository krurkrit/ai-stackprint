// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;
using AiStackprint.Ui;

using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;

using Xunit;

namespace AiStackprint.App.Tests;

public sealed class MainWindowPlaceTests : IDisposable
{
    public void Dispose()
    {
        var state = StateStore.Load();
        state.MainPosition = null;   // the tests after this one start at the usual size
        StateStore.Save(state);
    }

    [AvaloniaTheory]
    [InlineData(WindowState.Normal)]
    [InlineData(WindowState.Maximized)]
    [InlineData(WindowState.FullScreen)]
    public void The_window_opens_with_the_size_and_state_it_was_closed_with(WindowState left)
    {
        var first = new MainWindow();
        first.Show();
        (first.Width, first.Height) = (1100, 700);
        Dispatcher.UIThread.RunJobs();
        first.Close();   // the size to go back to is saved
        var second = new MainWindow();
        second.Show();
        second.WindowState = left;
        Dispatcher.UIThread.RunJobs();
        second.Close();

        var third = new MainWindow();

        Assert.Equal(left, third.WindowState);
        Assert.Equal((1100, 700), (StateStore.Load().MainPosition!.Width, StateStore.Load().MainPosition!.Height));
    }
}
