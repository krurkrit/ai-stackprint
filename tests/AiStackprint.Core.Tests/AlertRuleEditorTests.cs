// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using AiStackprint.Services;

using Xunit;

namespace AiStackprint.Core.Tests;

/// <summary>What the rule editor relies on: the preview of each condition and group, why a rule cannot be saved, the tree tidied on save, a copy for one app.</summary>
public sealed class AlertRuleEditorTests
{
    private static readonly DateTime _now = new(2026, 11, 12, 8, 42, 0, DateTimeKind.Local);
    private static readonly LimitSnapshot _snap = new("Max", [new("5-hour", 82, _now.AddHours(2)), new("Weekly", 66, _now.AddDays(5).AddHours(13))], _now);

    private static AlertNode Cond(string measure, string window, double above) => new() { Measure = measure, Window = window, Above = [above] };

    [Fact]
    public void The_preview_marks_every_condition_and_group_and_shows_the_alert()
    {
        var used = Cond("used", "Weekly", 90);
        var high = Cond("used", "5-hour", 80);
        var monthly = new AlertNode { Measure = "used", Window = "Monthly", Above = [1], Missing = "skip" };
        var group = new AlertNode { All = [high, monthly] };
        var rule = new AlertRule { Id = "x", Name = "busy", If = new AlertNode { Any = [used, group] } };

        var p = AlertRules.Preview(rule, "claude-code", "Claude Code", _snap, [], _now);
        Assert.False(p.Checks[used].Met);
        Assert.Equal("Weekly 66%", p.Checks[used].Now.English);
        Assert.True(p.Checks[high].Met);
        Assert.Null(p.Checks[monthly].Met);   // left out: no such window
        Assert.Equal("this app has no Monthly window", p.Checks[monthly].Now.English);
        Assert.True(p.Checks[group].Met);
        Assert.True(p.Checks[rule.If].Met);
        Assert.Equal("Claude Code: busy", p.Alert!.Title.English);
        Assert.Equal("5-hour 82%.", p.Alert.Text.English);
    }

    [Fact]
    public void The_preview_says_when_a_condition_has_not_lasted_its_minutes()
    {
        var c = new AlertNode { Measure = "used", Window = "5-hour", Above = [80], For = 5 };
        var p = AlertRules.Preview(new AlertRule { Id = "x", If = c }, "claude-code", "Claude Code", _snap, [], _now);
        Assert.False(p.Checks[c].Met);
        Assert.Equal("5-hour 82%, not yet for 5 min", p.Checks[c].Now.English);
        Assert.Null(p.Alert);
        Assert.Empty(AlertRules.Preview(new AlertRule { Id = "r", Event = "resets" }, "a", "A", _snap, [], _now).Checks);
    }

    [Theory]
    [InlineData("""{ "measure": "used", "window": "long", "above": [] }""", "Each condition needs a value: a number, or numbers with commas.")]
    [InlineData("""{ "measure": "used", "window": "long", "above": 120 }""", "A percent is 100 at most.")]
    [InlineData("""{ "measure": "overPace", "window": "long", "above": 120, "unit": "%" }""", null)]
    [InlineData("""{ "measure": "fullIn", "window": "long", "below": [10, 20] }""", "Only \"used\" and \"time passed\" take several values.")]
    [InlineData("""{ "measure": "used", "window": "long", "above": 80, "for": 200 }""", "\"For\" is 0 to 120 minutes.")]
    [InlineData("""{ "measure": "nope", "window": "long", "above": 80 }""", "Pick what a condition measures.")]
    [InlineData("""{ "all": [ { "measure": "used", "above": 80 }, { "any": [] } ] }""", "A group is empty: add a condition to it, or remove it.")]
    public void A_rule_that_cannot_be_saved_says_why(string node, string? problem)
    {
        var n = System.Text.Json.JsonSerializer.Deserialize<AlertNode>(node, new System.Text.Json.JsonSerializerOptions { PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase })!;
        Assert.Equal(problem, AlertRuleCheck.Problem(new AlertRule { If = n })?.English);
    }

    [Fact]
    public void Notes_and_groups_have_their_limits()
    {
        Assert.Equal("The note is longer than 80 characters.", AlertRuleCheck.Problem(new AlertRule { Event = "resets", Note = new string('n', 81) })!.English);
        Assert.Equal("Add a condition.", AlertRuleCheck.Problem(new AlertRule { If = new AlertNode { All = [] } })!.English);
        Assert.Equal("A rule has 8 conditions at most.", AlertRuleCheck.Problem(new AlertRule { If = new AlertNode { Any = [.. Enumerable.Range(0, 9).Select(_ => Cond("used", "long", 50))] } })!.English);
        var deep = new AlertNode { All = [new() { Any = [new() { All = [new() { Any = [Cond("used", "long", 50)] }] }] }] };
        Assert.Equal("Groups go 3 levels deep at most.", AlertRuleCheck.Problem(new AlertRule { If = deep })!.English);
    }

    [Fact]
    public void Saving_drops_empty_groups_and_unwraps_groups_of_one()
    {
        var a = Cond("used", "long", 50);
        var b = Cond("used", "short", 50);
        var tree = new AlertNode { All = [new() { Any = [a] }, new() { Any = [] }, b] };
        var s = AlertRuleCheck.Simplify(tree)!;
        Assert.Same(a, s.All![0]);
        Assert.Same(b, s.All[1]);
        Assert.Same(a, AlertRuleCheck.Simplify(new AlertNode { All = [a] }));
        Assert.Null(AlertRuleCheck.Simplify(new AlertNode { Any = [] }));
    }

    [Fact]
    public void An_all_apps_rule_given_one_app_becomes_a_copy_that_replaces_it_there()
    {
        var rules = SettingsStore.Defaults().AlertRules;
        var original = rules[0];
        var edited = AlertRuleCheck.Copy(original);
        edited.App = "claude-code";
        edited.If!.All![0].Above = [60];
        AlertRuleCheck.Put(rules, original, edited);
        Assert.Equal(6, rules.Count);   // the five defaults and the copy
        Assert.Same(original, rules[0]);
        Assert.Equal([80.0, 95.0], original.If!.All![0].Above!);   // the original is untouched
        Assert.Equal("short", rules[1].Overrides);
        Assert.NotEqual("short", rules[1].Id);
        Assert.Equal(["r"], AlertRules.Applicable(rules, "claude-code").Where(r => r.Overrides == "short").Select(r => r.Id[..1]));

        var again = AlertRuleCheck.Copy(original);   // the same app again: the copy is updated, not added twice
        again.App = "claude-code";
        AlertRuleCheck.Put(rules, original, again);
        Assert.Equal(6, rules.Count);   // the five defaults and the copy
        Assert.Equal([80.0, 95.0], rules[1].If!.All![0].Above!);

        var added = new AlertRule { Id = "short", If = new AlertNode { Any = [Cond("used", "long", 50)] } };
        AlertRuleCheck.Put(rules, null, added);   // a new rule: a fresh id, its group of one unwrapped
        Assert.NotEqual("short", rules[^1].Id);
        Assert.False(rules[^1].If!.IsGroup);
    }

    [Fact]
    public void A_copy_of_a_default_rule_for_one_app_keeps_the_default_text()
    {
        var copy = AlertRuleCheck.Copy(SettingsStore.Defaults().AlertRules[0]);
        copy.Id = "r123456";
        copy.Overrides = "short";
        copy.App = "claude-code";
        var s = SettingsStore.Defaults();
        s.AlertRules = [copy];
        var a = Assert.Single(new AlertRules().Check("claude-code", "Claude Code", _snap, [], s, new Dictionary<string, DateTime>(), null, _now, _now.ToUniversalTime(), out _));
        Assert.Equal("Claude Code: 5-hour limit at 82%", a.Title.English);
        Assert.Equal(AlertKind.ShortNearlyFull, a.Kind);
    }
}
