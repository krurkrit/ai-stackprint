// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Globalization;

using AiStackprint.Models;

namespace AiStackprint.Services;

/// <summary>
/// Decides which alerts to send after a reading, from the alert rules (<see cref="Settings.AlertRules"/>). Each alert is sent at most once per key
/// (<see cref="UiState.AlertsSent"/>; keys older than <see cref="KeepKeys"/> are dropped).
/// While a rule is muted (outside its active hours, or alerts paused) it is not checked; the first check after the mute is silent: what is due then is
/// marked sent and not shown, so nothing from the muted time comes late.
/// </summary>
public sealed partial class AlertRules
{
    public static readonly TimeSpan KeepKeys = TimeSpan.FromDays(8);
    public const string AllApps = "*";
    private static readonly TimeSpan _sameReset = TimeSpan.FromHours(1), _againAfter = TimeSpan.FromMinutes(30);
    private static readonly CultureInfo _en = CultureInfo.InvariantCulture;

    /// <summary>The windows each app's rule saw at its last check (app|rule), to tell a reset.</summary>
    private readonly Dictionary<string, List<LimitWindow>> _prev = [];

    /// <summary>App|rule muted since its last check: its next check is silent.</summary>
    private readonly HashSet<string> _muted = [];

    /// <summary>For <c>"once": "again"</c>: when the conditions became true, and when they were last true (app|rule).</summary>
    private readonly Dictionary<string, (DateTime Start, DateTime Last)> _episodes = [];

    /// <summary>The alerts to send now; <paramref name="sent"/> gets their keys (and loses old ones). <paramref name="changed"/>: <paramref name="sent"/> changed and should be saved.</summary>
    public List<Alert> Check(string appId, string app, LimitSnapshot now, IReadOnlyList<LimitReading> history, Settings s, IDictionary<string, DateTime> sent,
        DateTime? pausedUntilUtc, DateTime nowLocal, DateTime nowUtc, out bool changed)
    {
        changed = false;
        foreach (var old in sent.Where(k => nowUtc - k.Value > (k.Key.StartsWith(SpendAlerts.KeyPrefix, StringComparison.Ordinal) ? SpendAlerts.KeepKeys : KeepKeys)).Select(k => k.Key).ToList())
        {
            sent.Remove(old);
            changed = true;
        }

        var rules = Applicable(s.AlertRules, appId);
        if (!s.AlertsEnabled)
        {
            foreach (var r in rules)
            {
                _prev[$"{appId}|{r.Id}"] = now.Windows;
            }

            return [];
        }

        var paused = pausedUntilUtc is { } p && p > nowUtc;
        AlertContext? ctx = null;
        var send = new List<Alert>();
        foreach (var rule in rules)
        {
            var k = $"{appId}|{rule.Id}";
            if (paused || (rule.Hours ?? s.AlertHours).Muted(nowLocal))
            {
                _muted.Add(k);
                continue;
            }

            var silent = _muted.Remove(k);
            ctx ??= new AlertContext(now, history, nowLocal);
            var prev = _prev.GetValueOrDefault(k) ?? history.LastOrDefault(r => r.At < now.FetchedAt.AddSeconds(-1))?.Windows;
            _prev[k] = now.Windows;
            foreach (var a in Due(rule, appId, app, ctx, prev))
            {
                if (sent.ContainsKey(a.Key))
                {
                    continue;
                }

                sent[a.Key] = nowUtc;
                changed = true;
                if (!silent)
                {
                    send.Add(a);
                }
            }
        }

        return send;
    }

    /// <summary>
    /// The rules that apply to an app: those that are on for it, and the "*" rules that are on, except one a rule of this app replaces
    /// (<see cref="AlertRule.Overrides"/>, on or off: turning the copy off silences that rule for the app).
    /// </summary>
    public static List<AlertRule> Applicable(IReadOnlyList<AlertRule> rules, string appId) =>
        [.. rules.Where(r => r.On && (r.App == appId || (r.App == AllApps && !rules.Any(o => o.App == appId && o.Overrides == r.Id))))];

    private List<Alert> Due(AlertRule rule, string appId, string app, AlertContext ctx, List<LimitWindow>? prev)
    {
        if (rule.Event == AlertRuleCheck.ResetsEvent)
        {
            var w = ctx.Window(rule.Window);
            return w?.ResetsAt is { } reset && prev?.FirstOrDefault(x => x.Name == w.Name) is { ResetsAt: { } old } before && (reset - old).Duration() >= _sameReset
                ? [ResetAlert(rule, appId, app, w, before, old)]
                : [];
        }

        if (rule.If is not { } tree || Eval(tree, ctx, "") is not { State: State.True, Hit: { } hit })
        {
            return [];
        }

        var key = $"rule|{rule.Id}|{appId}|{Once(rule, appId, ctx)}|{hit.Branch}|{hit.Level?.ToString("0.##", _en)}";
        return [Make(rule, appId, app, ctx, hit, key)];
    }

    /// <summary>What re-arms the rule, as part of its key: a window's reset (rounded to the hour), the day, or the start of the time its conditions have been true.</summary>
    private string Once(AlertRule rule, string appId, AlertContext ctx)
    {
        if (rule.Once == "again")
        {
            var k = $"{appId}|{rule.Id}";
            var e = _episodes.TryGetValue(k, out var last) && ctx.Now - last.Last < _againAfter ? (last.Start, ctx.Now) : (ctx.Now, ctx.Now);
            _episodes[k] = e;
            return "again" + e.Item1.ToString("yyyyMMddHHmm", _en);
        }

        return rule.Once != "day" && ctx.Window(rule.Once)?.ResetsAt is { } reset ? Hour(reset) : ctx.Now.ToString("yyyyMMdd", _en);
    }

    /// <summary>"2 d 15 h", "15 h" or "40 min".</summary>
    public static string Span(TimeSpan t) => t.TotalHours >= 24 ? $"{(int)t.TotalDays} d {t.Hours} h" : t.TotalHours >= 1 ? $"{(int)t.TotalHours} h" : $"{Math.Max(1, t.Minutes)} min";

    /// <summary>A reset time rounded to the hour: providers' reset times move by seconds between readings.</summary>
    private static string Hour(DateTime t) => t.AddMinutes(30).ToString("yyyyMMddHH", _en);
}
