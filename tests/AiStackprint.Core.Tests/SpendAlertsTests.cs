// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using AiStackprint.Services;

using Xunit;

namespace AiStackprint.Core.Tests;

/// <summary>The "spend" alert rule: day and month totals, one app or all, once per period, muted and paused, and its editor checks.</summary>
public sealed class SpendAlertsTests
{
    private static readonly DateTime _noon = new(2026, 12, 7, 12, 0, 0, DateTimeKind.Local);
    private static readonly DateTime _utc = new(2026, 12, 7, 11, 0, 0, DateTimeKind.Utc);
    private static readonly DateOnly _today = new(2026, 12, 7);
    private readonly Dictionary<string, DateTime> _sent = [];

    private static AlertRule Rule(decimal amount, string period = "day", string app = "*") =>
        new() { Id = "r1", App = app, Event = AlertRuleCheck.SpendEvent, Window = period, Amount = amount };

    private static Settings On(AlertRule rule)
    {
        var s = SettingsStore.Defaults();
        s.AlertsEnabled = true;
        s.AlertHours.Mode = "always";
        s.AlertRules = [rule];
        return s;
    }

    private static AppUsage Use(string app, params (DateOnly Day, decimal Cost)[] days) =>
        new(new AppDefinition { Id = app }, new UsageResult([.. days.Select(d => new UsageBucket(d.Day, "m", "p", 1, 1, 0, 0, 0, 1, 0, d.Cost))], 1, 1, false));

    private static readonly List<AppUsage> _usage =
    [
        Use("a", (_today, 6m), (_today.AddDays(-3), 30m), (_today.AddDays(-7), 100m)),   // the last is in November
        Use("b", (_today, 5m))
    ];

    private List<Alert> Check(Settings s, DateTime? paused = null) => SpendAlerts.Check(s, _usage, id => "App " + id, _sent, paused, _noon, _utc, out _);

    [Theory]
    [InlineData("day", "*", 11)]
    [InlineData("day", "a", 6)]
    [InlineData("month", "*", 41)]
    [InlineData("month", "b", 5)]
    public void Spent_is_the_period_of_the_rules_apps(string period, string app, int spent) =>
        Assert.Equal(spent, SpendAlerts.Spent(Rule(1, period, app), _usage, _today));

    [Fact]
    public void A_rule_of_a_project_counts_only_its_cost()
    {
        var rule = Rule(1);
        rule.Project = "p";
        Assert.Equal(11, SpendAlerts.Spent(rule, _usage, _today));
        Assert.Equal("All apps in p: Spend limit reached", SpendAlerts.Make(rule, _usage, id => id, _today)!.Title.English);
        rule.Project = "other";
        Assert.Null(SpendAlerts.Make(rule, _usage, id => id, _today));
    }

    [Fact]
    public void Reaching_the_amount_alerts_once()
    {
        var s = On(Rule(11));
        var a = Assert.Single(Check(s));
        Assert.Equal("All apps: Spend limit reached", a.Title.English);
        Assert.Equal("About $11 today, at or over your $11. Estimated from your logs.", a.Text.English);
        Assert.Equal("Usage", a.Page);
        Assert.Empty(Check(s));
        s.AlertRules[0].Amount = 10;   // a changed amount is a new limit
        Assert.Single(Check(s));
    }

    [Fact]
    public void Under_the_amount_or_paused_sends_and_marks_nothing()
    {
        Assert.Empty(Check(On(Rule(12))));
        Assert.Empty(Check(On(Rule(11)), _utc.AddHours(1)));
        Assert.Empty(_sent);
    }

    [Fact]
    public void A_saved_rule_keeps_a_known_period_and_a_positive_amount()
    {
        var r = Assert.Single(AlertRuleCheck.Clean([Rule(-4, "year")]));
        Assert.Equal(("day", 1m), (r.Window, r.Amount));
        Assert.NotNull(AlertRuleCheck.Problem(Rule(0)));
        Assert.Null(AlertRuleCheck.Problem(r));
        Assert.Equal("When the estimated cost of all apps together this month reaches $1,500", AlertRuleText.Sentence(Rule(1500, "month")).English);
    }

    [Fact]
    public void An_all_apps_rule_given_one_app_is_changed_not_copied()
    {
        var original = Rule(20);
        List<AlertRule> rules = [original];
        AlertRuleCheck.Put(rules, original, Rule(20, app: "a"));
        Assert.Equal("a", Assert.Single(rules).App);
    }
}
