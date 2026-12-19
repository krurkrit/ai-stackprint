// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;

namespace AiStackprint.Services;

/// <summary>
/// The "needs sign-in" alert rules (<see cref="AlertRuleCheck.SignInEvent"/>): after each reading, an app whose provider refused its saved sign-in
/// (<see cref="LimitState.SignInAgain"/>). Once per sign-in: the key stays while the sign-in is needed and goes with the next good reading. An expired access
/// token does not count (the app's own CLI renews it the next time it runs, so it shows after any idle night), nor does no sign-in found at all (it may be in
/// the keychain). While a rule is muted (hours, pause) nothing is marked, so it sends when the mute ends if the sign-in is still needed.
/// The text never names the account or holds the token.
/// </summary>
public static class SignInAlerts
{
    public const string KeyPrefix = "signin|";

    /// <summary>The states that need a sign-in.</summary>
    public static bool Needs(LimitState state) => state == LimitState.SignInAgain;

    /// <param name="sent">The keys already sent (<see cref="UiState.AlertsSent"/>); gets the new ones and loses those of an app that read well again.</param>
    /// <param name="changed"><paramref name="sent"/> changed and should be saved.</param>
    public static List<Alert> Check(Settings s, string appId, string app, LimitState state, IDictionary<string, DateTime> sent, DateTime? pausedUntilUtc,
        DateTime nowLocal, DateTime nowUtc, out bool changed)
    {
        changed = false;
        var send = new List<Alert>();
        var rules = AlertRules.Applicable(s.AlertRules, appId).Where(r => r.Event == AlertRuleCheck.SignInEvent).ToList();
        if (state == LimitState.Ok)
        {
            foreach (var key in sent.Keys.Where(k => k.StartsWith(KeyPrefix, StringComparison.Ordinal) && k.EndsWith("|" + appId, StringComparison.Ordinal)).ToList())
            {
                sent.Remove(key);   // signed in again: the next time it is needed, it alerts
                changed = true;
            }

            return send;
        }

        if (!s.AlertsEnabled || !Needs(state))
        {
            return send;
        }

        var paused = pausedUntilUtc is { } p && p > nowUtc;
        foreach (var rule in rules)
        {
            if (paused || (rule.Hours ?? s.AlertHours).Muted(nowLocal))
            {
                continue;
            }

            var key = $"{KeyPrefix}{rule.Id}|{appId}";
            if (!sent.TryGetValue(key, out var at))
            {
                send.Add(Make(rule, appId, app, key));
            }
            else if (nowUtc - at < TimeSpan.FromDays(1))
            {
                continue;
            }

            sent[key] = nowUtc;   // still needed: kept fresh once a day, so it is not dropped as old and sent again
            changed = true;
        }

        return send;
    }

    /// <summary>The alert a rule sends for an app whose saved sign-in was refused (also the dialog's preview).</summary>
    public static Alert Make(AlertRule rule, string appId, string app, string key) =>
        new(AlertKind.Rule, key, appId, $"{app}: {(rule.Name.Length > 0 ? rule.Name : "sign in again")}",
            $"{app} no longer accepts the saved sign-in. Live limits are paused until you sign in.", true, rule.Note, !rule.Sound)
        { Open = "Open " + app };
}
