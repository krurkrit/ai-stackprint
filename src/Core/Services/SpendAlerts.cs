// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Globalization;

using AiStackprint.Models;

namespace AiStackprint.Services;

/// <summary>
/// The "spend" alert rules (<see cref="AlertRuleCheck.SpendEvent"/>): the estimated cost from the logs of today or this month reaches the rule's
/// amount. A rule of all apps is their total. Once per rule, amount and day or month.
/// </summary>
public static class SpendAlerts
{
    public const string Day = "day", Month = "month", KeyPrefix = "spend|";

    /// <summary>A month's key is kept past the month, so it is not sent twice.</summary>
    public static readonly TimeSpan KeepKeys = TimeSpan.FromDays(32);

    private static readonly CultureInfo _en = CultureInfo.InvariantCulture;

    public static List<AlertRule> Rules(Settings s) => s.AlertsEnabled ? [.. s.AlertRules.Where(r => r.On && r.Event == AlertRuleCheck.SpendEvent)] : [];

    /// <summary>The first day of the period that has <paramref name="today"/>.</summary>
    public static DateOnly Start(string? period, DateOnly today) => period == Month ? new DateOnly(today.Year, today.Month, 1) : today;

    public static string PeriodName(string? period) => period == Month ? Month : Day;

    public static string Money(decimal amount) => "$" + amount.ToString("#,0.##", _en);

    /// <summary>The estimated cost <paramref name="rule"/> is about; 0 when nothing in the period has a price.</summary>
    public static decimal Spent(AlertRule rule, IEnumerable<AppUsage> usage, DateOnly today)
    {
        var first = Start(rule.Window, today);
        return AppUsage.CostOf(usage.Where(a => rule.App == AlertRules.AllApps || rule.App == a.App.Id)
            .SelectMany(a => a.Result.Buckets).Where(b => b.Day >= first && b.Day <= today && (rule.Project == null || b.Project == rule.Project))) ?? 0;
    }

    /// <summary>
    /// The alerts to send now. A muted or paused rule is left unmarked, so a limit still passed alerts after the mute.
    /// <paramref name="changed"/>: <paramref name="sent"/> changed and should be saved.
    /// </summary>
    public static List<Alert> Check(Settings s, IReadOnlyList<AppUsage> usage, Func<string, string> appName, IDictionary<string, DateTime> sent,
        DateTime? pausedUntilUtc, DateTime nowLocal, DateTime nowUtc, out bool changed)
    {
        changed = false;
        var send = new List<Alert>();
        var paused = pausedUntilUtc is { } p && p > nowUtc;
        var today = DateOnly.FromDateTime(nowLocal);
        foreach (var rule in Rules(s))
        {
            if (paused || (rule.Hours ?? s.AlertHours).Muted(nowLocal) || Make(rule, usage, appName, today) is not { } alert)
            {
                continue;
            }

            if (!sent.ContainsKey(alert.Key))
            {
                send.Add(alert);
                changed = true;
            }

            sent[alert.Key] = nowUtc;
        }

        return send;
    }

    /// <summary>The alert <paramref name="rule"/> would send now; null under its amount.</summary>
    public static Alert? Make(AlertRule rule, IReadOnlyList<AppUsage> usage, Func<string, string> appName, DateOnly today)
    {
        var amount = rule.Amount ?? AlertRuleCheck.DefaultAmount;
        var spent = Spent(rule, usage, today);
        if (spent < amount)
        {
            return null;
        }

        var all = rule.App == AlertRules.AllApps;
        var period = PeriodName(rule.Window);
        var key = $"{KeyPrefix}{rule.Id}|{rule.App}|{amount.ToString("0.##", _en)}|{Start(rule.Window, today).ToString("yyyyMMdd", _en)}|{period}|{rule.Project}";
        var who = all ? Phrase.Of("alerts.allApps") : Phrase.Raw(appName(rule.App));
        var title = AlertRules.Title(rule.Project == null ? who : Phrase.Of("alert.spend.in", ("app", who), ("project", rule.Project)), rule, Phrase.Of("alert.spend"));
        var text = period == Month
            ? Phrase.Of("alert.spend.month", ("cost", Money(Math.Round(spent, 2))), ("amount", Money(amount)))
            : Phrase.Of("alert.spend.day", ("cost", Money(Math.Round(spent, 2))), ("amount", Money(amount)));
        return new Alert(AlertKind.Rule, key, all ? "" : rule.App, title, text, Pause: true, rule.Note, Silent: !rule.Sound)
        {
            Page = all ? "Usage" : "Usage:" + rule.App
        };
    }
}
