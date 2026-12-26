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

public sealed class HealthPendingTests
{
    private static AppState State(bool projectsDone)
    {
        var s = new AppState { Health = [new HealthIssue("Safety", "skill-a", "claude-code", new Finding(Phrase.Raw("downloads and runs code."), true))] };
        if (projectsDone)
        {
            s.ProjectHealth = [new HealthIssue("Projects", "dx1", "claude-code", new Finding(Phrase.Raw("CLAUDE.md is over the limit."), true)), new HealthIssue("Projects", "dx1", "", new Finding(Phrase.Raw("Rule never loads."), false))];
        }

        return s;
    }

    [Fact]
    public void Health_counts_the_scan_and_the_projects_once_both_are_in()
    {
        Assert.False(State(false).HealthReady);
        var s = State(true);
        Assert.True(s.HealthReady);
        Assert.Equal(3, s.AllHealth.Count());
        Assert.Equal(2, s.AllHealth.Count(h => h.Finding.Warning));
        Assert.Single(State(false).AllHealth);   // before: only the scan's own
    }
}
