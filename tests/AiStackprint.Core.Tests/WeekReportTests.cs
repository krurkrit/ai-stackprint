// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using AiStackprint.Services;

using Xunit;

namespace AiStackprint.Core.Tests;

public sealed class WeekReportTests
{
    private static readonly DateOnly _today = new(2026, 12, 28);

    private static UsageBucket On(int daysAgo, long tokens, string project = "p") => new(_today.AddDays(-daysAgo), "m", project, tokens, 0, 0, 0, 0, 1, 0);

    private static SessionUse Session(int from, int to) => new($"{from}-{to}", "p", _today.AddDays(-from).ToDateTime(new(9, 0)), _today.AddDays(-to).ToDateTime(new(10, 0)), 1, 1, 1);

    private static AppUsage App(UsageBucket[] buckets, params SessionUse[] sessions) => new(new AppDefinition { Id = "a" }, new UsageResult([.. buckets], sessions.Length, 1, false, Spans: [.. sessions]));

    [Fact]
    public void The_last_seven_days_stand_beside_the_seven_before()
    {
        var week = WeekReport.Of([App([On(0, 10), On(0, 5), On(6, 20), On(7, 100), On(13, 50), On(14, 999)], Session(0, 0), Session(8, 6), Session(13, 13), Session(20, 14))], _today);

        Assert.Equal((35, 2, 2), (week.Now.Tokens, week.Now.Sessions, week.Now.Days));
        Assert.Equal([20, 0, 0, 0, 0, 0, 15], week.Now.PerDay);
        Assert.Equal((150, 2, 2), (week.Before!.Tokens, week.Before.Sessions, week.Before.Days));   // the session over both weeks counts in both
        Assert.Equal([50, 0, 0, 0, 0, 0, 100], week.Before.PerDay);
    }

    [Fact]
    public void Logs_that_do_not_go_back_two_weeks_are_not_compared()
    {
        Assert.Null(WeekReport.Of([App([On(0, 10), On(12, 10)])], _today).Before);
        Assert.NotNull(WeekReport.Of([App([On(0, 10), On(13, 10)])], _today).Before);
        Assert.Null(WeekReport.Of([App([On(0, 10), On(20, 10)])], _today).Before);   // nothing used in the week before
    }

    [Fact]
    public void An_app_with_one_database_counts_as_one_session()
    {
        Assert.Equal(2, WeekReport.Of([App([On(0, 10)]), App([On(1, 10)], Session(1, 1))], _today).Now.Sessions);
        Assert.Equal(0, WeekReport.Of([], _today).Now.Sessions);
    }

    [Fact]
    public void Projects_come_from_the_logs_and_a_session_without_a_folder_is_no_project()
    {
        var week = WeekReport.Of([App([On(0, 10, "shop"), On(1, 30, "docs"), On(9, 5, "old")]), App([On(2, 25, "Shop"), On(3, 90, "(unknown)"), On(13, 1, "")])], _today);

        Assert.Equal([("shop", 35L), ("docs", 30L)], week.Now.Projects);   // two apps in one folder are one project
        Assert.Equal([("old", 5L)], week.Before!.Projects);
        Assert.Empty(WeekReport.Of([App([On(0, 10, "(unknown)")])], _today).Now.Projects);
    }
}
