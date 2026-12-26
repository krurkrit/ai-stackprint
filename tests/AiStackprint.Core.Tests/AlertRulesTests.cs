// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Text.Json;

using AiStackprint.Models;
using AiStackprint.Services;

using Xunit;

namespace AiStackprint.Core.Tests;

/// <summary>The four default rules (short, early, left, reset), muting and pause. Custom rules, groups and "for" minutes: <c>AlertRulesTests.Custom.cs</c>.</summary>
public partial class AlertRulesTests
{
    private static readonly DateTime _now = new(2026, 11, 12, 8, 42, 0, DateTimeKind.Local);
    private static readonly DateTime _short = new(2026, 11, 12, 10, 40, 0, DateTimeKind.Local), _weekly = new(2026, 11, 17, 22, 0, 0, DateTimeKind.Local);
    private readonly AlertRules _alerts = new();
    private readonly Dictionary<string, DateTime> _sent = [];
    private readonly Settings _s = SettingsStore.Defaults();

    private static LimitSnapshot Snap(DateTime at, double five, double week, DateTime? weekReset = null, DateTime? fiveReset = null) =>
        new("Max", [new("5-hour", five, fiveReset ?? _short), new("Weekly", week, weekReset ?? _weekly)], at);

    private List<Alert> Check(LimitSnapshot s, DateTime? paused = null, IReadOnlyList<LimitReading>? history = null) =>
        _alerts.Check("claude-code", "Claude Code", s, history ?? [], _s, _sent, paused, s.FetchedAt, s.FetchedAt.ToUniversalTime(), out _);

    /// <summary>Keeps only these default rules.</summary>
    private void Only(params string[] ids) => _s.AlertRules = [.. _s.AlertRules.Where(r => ids.Contains(r.Id))];

    [Fact]
    public void The_defaults_are_five_rules()
    {
        Assert.Equal(["short", "early", "left", "reset", "instructions"], SettingsStore.Defaults().AlertRules.Select(r => r.Id));
        Assert.Equal("always", SettingsStore.Defaults().AlertHours.Mode);
    }

    [Fact]
    public void The_short_window_alerts_once_per_threshold_when_the_long_window_runs_short_too()
    {
        Only("short");
        Assert.Empty(Check(Snap(_now.AddMinutes(-30), 60, 66)));
        var a = Assert.Single(Check(Snap(_now, 82, 66)));
        Assert.Equal(AlertKind.ShortNearlyFull, a.Kind);
        Assert.Equal("Claude Code: 5-hour limit at 82%", a.Title.English);
        Assert.Contains("It resets at 10:40. At this pace the weekly limit is reached", a.Text.English);
        Assert.EndsWith("before its reset.", a.Text.English);
        Assert.True(a.Pause);
        Assert.Empty(Check(Snap(_now.AddMinutes(5), 84, 66)));   // still above 80: not again
        Assert.Empty(Check(Snap(_now.AddMinutes(10), 70, 66)));   // falling never alerts
        Assert.Empty(Check(Snap(_now.AddMinutes(15), 85, 66)));   // 80 again in the same window: sent already
        Assert.Contains("limit at 96%", Assert.Single(Check(Snap(_now.AddMinutes(20), 96, 67))).Title.English);
    }

    [Fact]
    public void A_full_short_window_says_nothing_while_the_week_lasts()
    {
        Only("short");
        Assert.Empty(Check(Snap(_now, 97, 11)));   // 11 % after 35 hours: the week lasts to its reset
    }

    [Fact]
    public void A_jump_past_both_thresholds_sends_one_alert()
    {
        Only("short");
        Check(Snap(_now.AddMinutes(-30), 10, 66));
        Assert.Single(Check(Snap(_now, 97, 66)));
        Assert.Empty(Check(Snap(_now.AddMinutes(5), 98, 66)));   // 80 is not sent after 95
    }

    [Fact]
    public void The_long_window_running_out_6_hours_early_alerts_once_a_day()
    {
        Only("early");
        var a = Assert.Single(Check(Snap(_now, 10, 66)));
        Assert.Equal(AlertKind.RunsOutEarly, a.Kind);
        Assert.Equal("Claude Code: weekly limit runs out early", a.Title.English);
        Assert.Matches(@"^At this pace it's reached \w{3} \d\d:\d\d, \d+ d \d+ h before the reset\. Slow to \d+\.\d% a day to last\.$", a.Text.English);
        Assert.Empty(Check(Snap(_now.AddHours(2), 10, 70)));
        Assert.Single(Check(Snap(_now.AddDays(1), 10, 80)));
        Assert.Equal(6, _s.AlertRules[0].If!.All![0].Above![0]);
    }

    [Fact]
    public void Running_out_early_needs_use_ahead_of_the_even_pace_and_a_day_of_the_window()
    {
        Only("early");
        var start = _weekly.AddDays(-7);
        static List<LimitReading> Before(DateTime at, double week) => [new(at, [new("5-hour", 10, _short), new("Weekly", week, _weekly)])];

        // 7.5 hours in, 1% to 5% in 3.75 hours: that rate fills the week early, but the window is young
        Assert.Empty(Check(Snap(start.AddHours(7.5), 10, 5), history: Before(start.AddHours(3.75), 1)));
        // 29 hours in, 10% used (even pace 17%): behind the even pace
        Assert.Empty(Check(Snap(start.AddHours(29), 10, 10), history: Before(start.AddHours(26), 8)));
        // 2 days in, 40% used (even pace 29%) and still climbing
        Assert.Single(Check(Snap(start.AddDays(2), 10, 40), history: Before(start.AddDays(2).AddHours(-6), 30)));
    }

    [Fact]
    public void A_new_long_window_sends_the_reset_alert_with_the_last_reading()
    {
        Only("reset");
        Check(Snap(_now, 10, 94));
        var a = Assert.Single(Check(Snap(_now.AddMinutes(5), 10, 0, _weekly.AddDays(7))));
        Assert.Equal(AlertKind.Reset, a.Kind);
        Assert.Equal("Claude Code: weekly limit reset", a.Title.English);
        Assert.Equal("You used 94% last week. Next reset Tue 22:00.", a.Text.English);
        Assert.False(a.Pause);

        _s.AlertRules[0].On = false;
        var other = new AlertRules();
        other.Check("x", "X", Snap(_now, 10, 50), [], _s, _sent, null, _now, _now.ToUniversalTime(), out _);
        Assert.Empty(other.Check("x", "X", Snap(_now.AddMinutes(5), 10, 0, _weekly.AddDays(7)), [], _s, _sent, null, _now, _now.ToUniversalTime(), out _));
    }

    [Fact]
    public void An_under_used_week_alerts_after_20_and_after_50_percent_of_it()
    {
        Only("left");
        var start = _weekly.AddDays(-7);
        var a = Assert.Single(Check(Snap(start.AddHours(168 * 0.3), 0, 10)));   // 10 % after 30 %: about 33 % by the reset
        Assert.Equal(AlertKind.UsageLeft, a.Kind);
        Assert.Equal("Claude Code: weekly limit under-used", a.Title.English);
        Assert.Matches(@"^30% of the week has passed\. At this pace about 33% is used by Tue 22:00; you can use about \d+\.\d% a day\.$", a.Text.English);
        Assert.Empty(Check(Snap(start.AddHours(168 * 0.4), 0, 13)));
        Assert.Single(Check(Snap(start.AddHours(168 * 0.55), 0, 20)));   // 50 % passed: once more
        Assert.Empty(Check(Snap(start.AddHours(168 * 0.6), 0, 20)));
    }

    [Fact]
    public void Room_to_use_more_when_even_every_5_hour_window_in_full_would_not_fill_the_week()
    {
        Only("left");
        var now = _weekly.AddHours(-20);
        DateTime old = now.AddHours(-1), next = now.AddHours(4);
        List<LimitReading> history =   // an earlier 5-hour window rose 20 % while the week rose 2 %: one full 5-hour window is 10 % of the week
            [new(now.AddHours(-6), [new("5-hour", 0, old), new("Weekly", 58, _weekly)]), new(now.AddHours(-5), [new("5-hour", 20, old), new("Weekly", 60, _weekly)])];

        // 40 % left: the rest of this window (8 %) and three more full ones (30 %) reach 98 % by the reset
        var a = Assert.Single(Check(Snap(now, 20, 60, fiveReset: next), history: history));
        Assert.Equal("Claude Code: room to use more", a.Title.English);
        Assert.Equal("Even using every 5-hour window in full, the weekly limit is not reached before its reset.", a.Text.English);

        var b = new AlertRules();   // 37 % left: full 1 h 30 before the reset
        var hit = Assert.Single(b.Check("claude-code", "Claude Code", Snap(now, 20, 63, fiveReset: next), history, _s, new Dictionary<string, DateTime>(), null, now, now.ToUniversalTime(), out _));
        Assert.Matches(@"^Using every 5-hour window in full, the weekly limit is reached \w{3} \d\d:\d\d, 1 h before its reset\.$", hit.Text.English);
        Assert.Empty(new AlertRules().Check("claude-code", "Claude Code", Snap(now, 20, 66, fiveReset: next), history, _s, new Dictionary<string, DateTime>(), null, now, now.ToUniversalTime(), out _));
    }

    [Fact]
    public void Outside_the_active_hours_alerts_are_skipped_not_sent_when_they_start()
    {
        Only("short");
        _s.AlertHours = new AlertHours { Mode = "not", From = "22:00", To = "08:00" };
        var day = new DateTime(2026, 11, 13, 0, 0, 0, DateTimeKind.Local);
        var five = day.AddHours(9);   // a 5-hour window from 04:00 to 09:00
        Assert.Empty(Check(Snap(day.AddHours(7.5), 85, 66, fiveReset: five)));    // 07:30: muted, not checked
        Assert.Empty(Check(Snap(day.AddHours(8.1), 86, 66, fiveReset: five)));    // 08:06: the silent check marks the 80 % one
        Assert.Contains("limit at 96%", Assert.Single(Check(Snap(day.AddHours(8.5), 96, 66, fiveReset: five))).Title.English);
    }

    [Fact]
    public void A_rule_with_its_own_hours_ignores_the_global_ones()
    {
        Only("short");
        _s.AlertHours = new AlertHours { Mode = "not", From = "22:00", To = "08:00" };
        _s.AlertRules[0].Hours = new AlertHours();   // any time
        var day = new DateTime(2026, 11, 13, 0, 0, 0, DateTimeKind.Local);
        Assert.Single(Check(Snap(day.AddHours(7.5), 85, 66, fiveReset: day.AddHours(9))));
    }

    [Fact]
    public void While_paused_rules_are_not_checked_and_the_first_check_after_is_silent()
    {
        Only("short");
        Check(Snap(_now.AddMinutes(-30), 10, 66));
        Assert.Empty(Check(Snap(_now, 85, 66), paused: _now.ToUniversalTime().AddHours(1)));
        Assert.Empty(Check(Snap(_now.AddMinutes(70), 86, 66)));   // after the pause: the 80 % one is not sent late
        Assert.Single(Check(Snap(_now.AddMinutes(75), 96, 66)));
    }

    [Fact]
    public void Switched_off_nothing_is_sent_and_old_keys_are_dropped()
    {
        _s.AlertsEnabled = false;
        _sent["short|old"] = _now.ToUniversalTime().AddDays(-9);
        _sent["short|new"] = _now.ToUniversalTime().AddDays(-1);
        Assert.Empty(_alerts.Check("claude-code", "Claude Code", Snap(_now, 99, 99), [], _s, _sent, null, _now, _now.ToUniversalTime(), out var changed));
        Assert.True(changed);
        Assert.Equal(["short|new"], _sent.Keys);
    }

    [Fact]
    public void Spans_read_in_days_hours_or_minutes()
    {
        Assert.Equal("2 d 15 h", LimitWords.Span(new TimeSpan(2, 15, 10, 0)).English);
        Assert.Equal("15 h", LimitWords.Span(TimeSpan.FromHours(15.5)).English);
        Assert.Equal("40 min", LimitWords.Span(TimeSpan.FromMinutes(40)).English);
    }

    private static AlertRule Rule(string json) => JsonSerializer.Deserialize<AlertRule>(json, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase })!;
}
