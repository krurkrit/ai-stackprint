// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using AiStackprint.Services;

using Xunit;

namespace AiStackprint.Core.Tests;

/// <summary>The "instructions" alert rule: near (80 %) and over the limit once each, again after dropping under, paused and muted hours, one alert per project.</summary>
public sealed class ContextAlertsTests
{
    private static readonly string _project = Path.Combine(Path.GetTempPath(), "proj");
    private static readonly DateTime _noon = new(2026, 12, 7, 12, 0, 0, DateTimeKind.Local);
    private static readonly DateTime _utc = new(2026, 12, 7, 11, 0, 0, DateTimeKind.Utc);
    private readonly Dictionary<string, DateTime> _sent = [];

    private static Settings On()
    {
        var s = SettingsStore.Defaults();
        s.AlertsEnabled = true;
        s.AlertHours.Mode = "always";
        return s;
    }

    private static ContextUse Use(long used, string app = "codex-cli", string? start = null) =>
        new(_project, app, start ?? _project, used, 32_768, "bytes");

    private List<Alert> Check(Settings s, params ContextUse[] uses) => ContextAlerts.Check(s, uses, a => a == "codex-cli" ? "Codex CLI" : a, _sent, null, _noon, _utc, out _);

    [Theory]
    [InlineData(26_000, ContextLevel.Fine)]
    [InlineData(26_215, ContextLevel.Near)]   // 80 % of 32,768 is 26,214.4
    [InlineData(32_768, ContextLevel.Near)]   // exactly full is not over
    [InlineData(32_769, ContextLevel.Over)]
    public void Levels_are_80_percent_and_over_the_limit(long used, ContextLevel level) => Assert.Equal(level, ContextUse.Of(used, 32_768));

    [Fact]
    public void Near_then_over_each_alert_once_and_again_after_dropping_under()
    {
        var s = On();
        Assert.Empty(Check(s, Use(20_000)));
        var near = Assert.Single(Check(s, Use(27_900)));
        Assert.Equal("proj: Instruction files near the limit", near.Title.English);
        Assert.Equal("Codex CLI: 27,900 of 32,768 bytes (85%)", near.Text.English);
        Assert.Equal("Project:" + _project, near.Page);
        Assert.Empty(Check(s, Use(28_000)));   // still near: sent already
        Assert.Contains("over the limit (122%)", Assert.Single(Check(s, Use(40_004))).Text.English);
        Assert.Empty(Check(s, Use(40_004)));
        Assert.Empty(Check(s, Use(10_000)));   // under the share: re-armed
        Assert.Empty(_sent);
        Assert.Single(Check(s, Use(27_000)));
    }

    [Fact]
    public void One_alert_per_project_with_each_start_folder()
    {
        var api = Path.Combine(_project, "services", "api");
        var a = Assert.Single(Check(On(), Use(27_000), Use(40_000, start: api)));
        Assert.Equal("Codex CLI from services/api: 40,000 of 32,768 bytes, over the limit (122%)\nCodex CLI: 27,000 of 32,768 bytes (82%)", a.Text.English);
    }

    [Fact]
    public void Nothing_when_alerts_are_off_paused_muted_or_the_rule_is_off()
    {
        var s = On();
        s.AlertsEnabled = false;
        Assert.Empty(Check(s, Use(40_000)));

        s = On();
        Assert.Empty(ContextAlerts.Check(s, [Use(40_000)], a => a, _sent, _utc.AddHours(1), _noon, _utc, out _));
        s.AlertHours.Mode = "not";
        s.AlertHours.From = "11:00";
        s.AlertHours.To = "13:00";
        Assert.Empty(Check(s, Use(40_000)));
        Assert.Empty(_sent);   // checked again after the next scan

        s = On();
        s.AlertRules.Single(r => r.Event == AlertRuleCheck.InstructionsEvent).On = false;
        Assert.Empty(Check(s, Use(40_000)));
    }

    [Fact]
    public void The_rule_share_and_app_choose_what_alerts()
    {
        var s = On();
        var rule = s.AlertRules.Single(r => r.Event == AlertRuleCheck.InstructionsEvent);
        rule.Percent = 95;
        rule.App = "claude-code";
        Assert.Empty(Check(s, Use(32_000)));
        Assert.Single(Check(s, Use(32_000, "claude-code")));
        Assert.Equal(1, ContextAlerts.Preview(rule, [Use(32_000, "claude-code"), Use(1_000, "claude-code")], a => a)?.Projects);
    }

    [Fact]
    public void Clean_keeps_the_instructions_event_and_clamps_its_share()
    {
        var rules = AlertRuleCheck.Clean([new AlertRule { Id = "i", Name = "n", App = "*", Event = AlertRuleCheck.InstructionsEvent, Percent = 250, Window = "long", If = new AlertNode { Measure = "used" } }]);
        var r = Assert.Single(rules);
        Assert.Equal(100, r.Percent);
        Assert.Null(r.If);
        Assert.Null(r.Window);
        Assert.Null(AlertRuleCheck.Problem(r));
        Assert.Equal("When a project's instruction files reach 100% of an app's limit", AlertRuleText.Sentence(r).English);
    }

    [Fact]
    public void Char_offset_counts_utf8_bytes()
    {
        var r = new ContextReport("codex-cli", "bytes", 10, null, [], []);
        Assert.Equal(3, r.CharOffset("abcé€", 3));
        Assert.Equal(4, r.CharOffset("abcé€", 5));   // é is two bytes
        Assert.Equal(3, r.CharOffset("abcé€", 4));   // half of é: before it
        Assert.Equal(2, new ContextReport("claude-code", "characters", 10, null, [], []).CharOffset("abcd", 2));
    }

    [Fact]
    public void Every_context_rule_says_how_it_reads()
    {
        Assert.All(ContextBudget.Rules, r => Assert.NotEmpty(ContextHow.For(r.Id)));
        Assert.Contains(ContextHow.For("codex"), l => l.Topic == "how.priority");
        Assert.All(ContextBudget.Rules.SelectMany(r => ContextHow.For(r.Id)), l => Assert.True(EnglishTexts.All.ContainsKey(l.Topic) && EnglishTexts.All.ContainsKey(l.Text), l.Text));
        Assert.Empty(ContextHow.For("none"));
    }
}
