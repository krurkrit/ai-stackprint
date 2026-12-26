// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using AiStackprint.Services;

using Xunit;

namespace AiStackprint.Core.Tests;

/// <summary>Rules of your own: AND / OR groups, "for M minutes", a window an app does not have, a rule of one app replacing an all-apps rule.</summary>
public partial class AlertRulesTests
{
    /// <summary>1 OR (2 AND 3): weekly at 90 %, or the 5-hour window 20 points over its pace for 5 minutes while the week fills within 15 minutes.</summary>
    private const string SlowDown = """
        { "id": "slow", "name": "slow down", "app": "*", "once": "long", "note": "switch to Sonnet", "sound": false,
          "if": { "any": [ { "measure": "used", "window": "Weekly", "above": 90 },
                           { "all": [ { "measure": "overPace", "window": "5-hour", "above": 20, "for": 5 },
                                      { "measure": "fullIn", "window": "Weekly", "below": 15 } ] } ] } }
        """;

    /// <summary>One reading a minute from 08:30: the week rises a point a minute from 75 %; the 5-hour window is at <paramref name="five"/> until <paramref name="highFrom"/>, then 90 %.</summary>
    private static List<LimitReading> Minutes(DateTime until, double five, DateTime highFrom)
    {
        var list = new List<LimitReading>();
        for (var t = new DateTime(2026, 11, 12, 8, 30, 0, DateTimeKind.Local); t < until; t = t.AddMinutes(1))
        {
            list.Add(new(t, [new("5-hour", t >= highFrom ? 90 : five, _short), new("Weekly", 75 + (t - new DateTime(2026, 11, 12, 8, 30, 0, DateTimeKind.Local)).TotalMinutes, _weekly)]));
        }

        return list;
    }

    [Fact]
    public void A_nested_group_alerts_on_its_branch_with_each_condition_in_the_text()
    {
        _s.AlertRules = [Rule(SlowDown)];
        var history = Minutes(_now, 90, DateTime.MinValue);
        var a = Assert.Single(Check(Snap(_now, 90, 87), history: history));
        Assert.Equal(AlertKind.Rule, a.Kind);
        Assert.Equal("Claude Code: slow down", a.Title.English);
        Assert.Equal("5-hour 90% (pace 61%) for 5 min; Weekly 87%, full about 08:55 at this rate.", a.Text.English);
        Assert.Equal("switch to Sonnet", a.Note);
        Assert.True(a.Silent);
        Assert.Empty(Check(Snap(_now.AddMinutes(1), 90, 88), history: history));   // once per weekly window
    }

    [Fact]
    public void For_minutes_needs_every_reading_of_those_minutes()
    {
        _s.AlertRules = [Rule(SlowDown)];
        var highFrom = _now.AddMinutes(-4);   // over its pace only since 08:38
        Assert.Empty(Check(Snap(_now, 90, 87), history: Minutes(_now, 60, highFrom)));
        var later = _now.AddMinutes(1);   // 08:43: every reading since 08:38 is over
        Assert.Single(Check(Snap(later, 90, 88), history: Minutes(later, 60, highFrom)));
    }

    [Fact]
    public void The_other_branch_of_an_or_group_alerts_alone()
    {
        _s.AlertRules = [Rule(SlowDown)];
        Assert.Equal("Weekly 92%.", Assert.Single(Check(Snap(_now, 10, 92))).Text.English);
    }

    [Fact]
    public void A_condition_on_a_window_the_app_lacks_is_false_or_left_out()
    {
        var weeklyOnly = new LimitSnapshot("Plus", [new("Weekly", 66, _weekly)], _now);
        const string Both = """
            { "id": "both", "name": "both", "once": "day",
              "if": { "all": [ { "measure": "used", "window": "5-hour", "above": 1 MISSING },
                               { "measure": "used", "window": "Weekly", "above": 50 } ] } }
            """;
        _s.AlertRules = [Rule(Both.Replace(" MISSING", ""))];
        Assert.Empty(Check(weeklyOnly));
        _s.AlertRules = [Rule(Both.Replace(" MISSING", ", \"missing\": \"skip\""))];
        Assert.Equal("Claude Code: both", Assert.Single(Check(weeklyOnly)).Title.English);
    }

    [Fact]
    public void A_rule_of_one_app_replaces_the_all_apps_rule_it_overrides()
    {
        List<AlertRule> rules =
        [
            Rule("""{ "id": "a", "app": "*", "if": { "measure": "used", "window": "short", "above": 80 } }"""),
            Rule("""{ "id": "b", "app": "claude-code", "overrides": "a", "if": { "measure": "used", "window": "short", "above": 60 } }"""),
            Rule("""{ "id": "c", "app": "*", "if": { "measure": "used", "window": "long", "above": 90 } }""")
        ];
        Assert.Equal(["b", "c"], AlertRules.Applicable(rules, "claude-code").Select(r => r.Id).Order());
        Assert.Equal(["a", "c"], AlertRules.Applicable(rules, "codex-cli").Select(r => r.Id).Order());
        rules[1].On = false;   // the copy turned off: that rule is off for this app
        Assert.Equal(["c"], AlertRules.Applicable(rules, "claude-code").Select(r => r.Id));
    }

    [Fact]
    public void Once_again_alerts_again_after_the_conditions_were_false_for_30_minutes()
    {
        _s.AlertRules = [Rule("""{ "id": "g", "name": "high", "once": "again", "if": { "measure": "used", "window": "Weekly", "above": 80 } }""")];
        Assert.Single(Check(Snap(_now, 10, 81)));
        Assert.Empty(Check(Snap(_now.AddMinutes(10), 10, 82)));
        Assert.Empty(Check(Snap(_now.AddMinutes(20), 10, 70)));   // false
        Assert.Single(Check(Snap(_now.AddMinutes(60), 10, 85)));   // true again after more than 30 minutes
    }
}
