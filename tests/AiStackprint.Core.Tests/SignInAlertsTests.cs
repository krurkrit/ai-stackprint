// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using AiStackprint.Services;

using Xunit;

namespace AiStackprint.Core.Tests;

/// <summary>The "needs sign-in" event, and the rule "Alert me…" on a limits card starts from.</summary>
public sealed class SignInAlertsTests
{
    private static readonly DateTime _noon = new(2026, 12, 19, 12, 0, 0, DateTimeKind.Local);
    private static readonly DateTime _utc = new(2026, 12, 19, 11, 0, 0, DateTimeKind.Utc);
    private readonly Dictionary<string, DateTime> _sent = [];

    private static Settings With(string app = AlertRules.AllApps)
    {
        var s = SettingsStore.Defaults();
        s.AlertsEnabled = true;
        s.AlertHours.Mode = "always";
        s.AlertRules.Add(new AlertRule { Id = "si", Name = "", App = app, Once = "long", Event = AlertRuleCheck.SignInEvent });
        return s;
    }

    private List<Alert> Check(Settings s, LimitState state, DateTime? utc = null, string app = "codex-cli") =>
        SignInAlerts.Check(s, app, "Codex", state, _sent, null, _noon, utc ?? _utc, out _);

    [Fact]
    public void A_refused_sign_in_alerts_once_until_a_good_reading()
    {
        var s = With();

        var a = Assert.Single(Check(s, LimitState.SignInAgain));
        Assert.Equal("Codex: sign in again", a.Title.English);
        Assert.Equal("Codex no longer accepts the saved sign-in. Live limits are paused until you sign in.", a.Text.English);
        Assert.Equal(("codex-cli", "Open Codex", true), (a.AppId, a.Open!.English, a.Pause));
        Assert.Empty(Check(s, LimitState.SignInAgain));
        Assert.Empty(Check(s, LimitState.SignInAgain, _utc.AddDays(3)));   // still needed: no reminder, the key is kept fresh
        Assert.Equal(_utc.AddDays(3), _sent.Values.Single());

        Assert.Empty(Check(s, LimitState.Ok));
        Assert.Empty(_sent);
        Assert.Single(Check(s, LimitState.SignInAgain));
    }

    [Fact]
    public void An_expired_token_no_sign_in_found_other_failures_and_other_apps_do_not_alert()
    {
        var s = With("claude-code");

        Assert.Empty(Check(s, LimitState.SignInAgain));                    // the rule is for Claude Code
        Assert.Empty(Check(s, LimitState.Expired, app: "claude-code"));    // the CLI renews it the next time it runs: after any idle night
        Assert.Empty(Check(s, LimitState.NoSignIn, app: "claude-code"));   // maybe in the keychain
        Assert.Empty(Check(s, LimitState.Offline, app: "claude-code"));
        Assert.Single(Check(s, LimitState.SignInAgain, app: "claude-code"));
    }

    [Fact]
    public void While_muted_nothing_is_marked_so_it_sends_after_the_mute()
    {
        var s = With();
        s.AlertHours.Mode = "not";
        s.AlertHours.From = "11:00";
        s.AlertHours.To = "13:00";

        Assert.Empty(Check(s, LimitState.SignInAgain));
        Assert.Empty(_sent);
        s.AlertHours.Mode = "always";
        Assert.Single(Check(s, LimitState.SignInAgain));

        s.AlertsEnabled = false;
        Assert.Empty(SignInAlerts.Check(s, "claude-code", "Claude Code", LimitState.SignInAgain, _sent, null, _noon, _utc, out _));
    }

    [Fact]
    public void The_event_is_kept_on_load_and_reads_as_a_sentence()
    {
        var kept = Assert.Single(AlertRuleCheck.Clean([new AlertRule { Id = "si", App = "*", Event = AlertRuleCheck.SignInEvent, Window = "long" }]));

        Assert.Null(kept.Window);
        Assert.Null(AlertRuleCheck.Problem(kept));
        Assert.Equal("When an app needs sign-in again", AlertRuleText.Sentence(kept).English);
        var due = new AlertRules().Check("codex-cli", "Codex", new LimitSnapshot(null, [new("5-hour", 50, _utc.AddHours(2))], _utc), [], With(), _sent, null, _noon, _utc, out _);
        Assert.DoesNotContain(due, x => x.Key.Contains("|si|", StringComparison.Ordinal));   // the limit rules leave it alone
    }

    [Fact]
    public void Alert_me_starts_from_the_apps_shortest_window()
    {
        var r = AlertRuleCheck.ForApp("claude-code", ["Weekly", "5-hour", "Weekly (Opus)"]);

        Assert.Equal(("claude-code", "5-hour", ""), (r.App, r.Once, r.Id));
        var c = Assert.Single(r.If!.Items);
        Assert.Equal(("used", "5-hour", 80d), (c.Measure, c.Window, c.Above!.Single()));
        Assert.Equal("short", AlertRuleCheck.ForApp("cursor", ["Included usage"]).Once);   // no known length
        Assert.Null(AlertRuleCheck.Problem(r));
    }
}
