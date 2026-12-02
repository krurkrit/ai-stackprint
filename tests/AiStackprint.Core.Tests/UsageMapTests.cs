// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

using Xunit;

namespace AiStackprint.Core.Tests;

public sealed class UsageMapTests
{
    private static UsageBucket B(DateOnly day, string project, decimal? cost, long tokens = 100) =>
        new(day, "m", project, tokens, 0, 0, 0, 0, 1, 0, cost);

    private static readonly DateOnly _d1 = new(2026, 11, 2), _d3 = new(2026, 11, 4);

    [Fact]
    public void Cost_per_project_and_day_the_biggest_project_first_and_the_rest_summed_as_Other()
    {
        List<UsageBucket> b = [B(_d1, "/w/shop", 3), B(_d1.AddDays(1), "/w/shop", 1), B(_d1, "/w/notes", 2), B(_d3, "/w/dx1", 0.5m), B(_d3, "/w/misc", 0.25m), B(_d3.AddDays(-9), "/w/old", 99)];

        var m = UsageMap.Build(b, _d1, _d3, 2);

        Assert.True(m.Money);
        Assert.Equal(["shop", "notes", "Other"], m.Rows.Select(r => r.Name));
        Assert.Equal([3.0, 1, 0], m.Rows[0].Values);
        Assert.Equal(4, m.Rows[0].Total);
        Assert.Equal([0.0, 0, 0.75], m.Rows[2].Values);   // dx1 + misc; "old" is outside the period
        Assert.Null(m.Rows[2].Project);
        Assert.Equal(3, m.Max);
    }

    [Fact]
    public void Without_any_price_the_tokens_are_shown_instead_and_a_cell_has_a_step_by_its_share()
    {
        var m = UsageMap.Build([B(_d1, "/w/a", null, 400), B(_d1, "/w/b", null, 4)], _d1, _d3, 5);

        Assert.False(m.Money);
        Assert.Equal(400, m.Max);
        Assert.Equal(4, m.Level(400, 4));
        Assert.Equal(1, m.Level(4, 4));   // 1 % of the largest: still one step, not nothing
        Assert.Equal(0, m.Level(0, 4));
    }

    [Fact]
    public void A_cell_lists_the_sessions_that_had_replies_on_that_day_in_that_project()
    {
        var t = new DateTime(2026, 11, 2, 9, 0, 0, DateTimeKind.Local);
        List<SessionUse> s =
        [
            new("late", "/w/shop", t.AddHours(5), t.AddHours(6), 10, 2, 5), new("early", "/w/shop", t, t.AddHours(1), 10, 2, 5),
            new("overnight", "/w/shop", t.AddDays(-1).AddHours(20), t.AddHours(1), 10, 2, 5), new("other-project", "/w/notes", t, t.AddHours(1), 10, 2, 5),
            new("next-day", "/w/shop", t.AddDays(1), t.AddDays(1).AddHours(1), 10, 2, 5)
        ];

        var shop = UsageMap.SessionsOn(s, _d1, "/w/shop", new HashSet<string> { "/w/shop" });
        var rest = UsageMap.SessionsOn(s, _d1, null, new HashSet<string> { "/w/shop" });

        Assert.Equal(["overnight", "early", "late"], shop.Select(x => x.Path));
        Assert.Equal(["other-project"], rest.Select(x => x.Path));
    }

    [Theory]
    [InlineData("/home/me/shop", "shop")]
    [InlineData("C:\\Work\\dx1\\", "dx1")]
    [InlineData("", "No project")]
    public void A_project_is_named_by_its_folder(string path, string name) => Assert.Equal(name, UsageMap.Name(path));
}
