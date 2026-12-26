// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Globalization;

using AiStackprint.Models;

namespace AiStackprint.Services;

/// <summary>An alert rule read back as one sentence for the settings page: "Short window used at least 80%, 95% and Long window … (A or (B and C))".</summary>
public static class AlertRuleText
{
    private static readonly CultureInfo _en = CultureInfo.InvariantCulture;

    public static Phrase Sentence(AlertRule r) => r.Event switch
    {
        AlertRuleCheck.ResetsEvent => Phrase.Of("rule.says.resets", ("window", WindowInText(r.Window))),
        AlertRuleCheck.SignInEvent => r.App == AlertRules.AllApps ? Phrase.Of("rule.says.signIn.any") : Phrase.Of("rule.says.signIn"),
        AlertRuleCheck.InstructionsEvent => Phrase.Of("rule.says.instructions", ("percent", r.Percent ?? AlertRuleCheck.DefaultPercent)),
        AlertRuleCheck.SpendEvent => Spend(r),
        _ => r.If is { } n ? Phrase.Of("rule.says.when", ("conditions", Node(n, true))) : Phrase.Raw("")
    };

    private static Phrase Spend(AlertRule r)
    {
        var amount = SpendAlerts.Money(r.Amount ?? AlertRuleCheck.DefaultAmount);
        var month = SpendAlerts.PeriodName(r.Window) == SpendAlerts.Month;
        if (r.Project is { } project)
        {
            return r.App == AlertRules.AllApps
                ? month ? Phrase.Of("rule.says.spend.all.month.project", ("project", project), ("amount", amount)) : Phrase.Of("rule.says.spend.all.day.project", ("project", project), ("amount", amount))
                : month ? Phrase.Of("rule.says.spend.month.project", ("project", project), ("amount", amount)) : Phrase.Of("rule.says.spend.day.project", ("project", project), ("amount", amount));
        }

        return r.App == AlertRules.AllApps
            ? month ? Phrase.Of("rule.says.spend.all.month", ("amount", amount)) : Phrase.Of("rule.says.spend.all.day", ("amount", amount))
            : month ? Phrase.Of("rule.says.spend.month", ("amount", amount)) : Phrase.Of("rule.says.spend.day", ("amount", amount));
    }

    /// <summary>"Short window", "Long window", or the window's own name.</summary>
    public static Phrase Window(string? name) => name switch
    {
        "short" => Phrase.Of("rule.window.short"),
        null or "long" => Phrase.Of("rule.window.long"),
        _ => LimitWords.Window(name)
    };

    /// <summary><see cref="Window"/> inside a sentence.</summary>
    public static Phrase WindowInText(string? name) => name switch
    {
        "short" => Phrase.Of("rule.window.shortInText"),
        null or "long" => Phrase.Of("rule.window.longInText"),
        _ => LimitWords.InText(name)
    };

    /// <summary>The active hours in words: "any time", "not between 22:00 and 08:00, every day".</summary>
    public static Phrase Hours(AlertHours h)
    {
        var days = h.Days.Count == 0 || h.Days.Count == 7 ? Phrase.Of("rule.days.every")
            : h.Days.Order().SequenceEqual([1, 2, 3, 4, 5]) ? Phrase.Of("rule.days.weekdays")
            : h.Days.Order().SequenceEqual([0, 6]) ? Phrase.Of("rule.days.weekends")
            : Phrase.List(h.Days.Order().Select(d => Phrase.Date(new DateTime(2023, 1, 1 + d, 0, 0, 0, DateTimeKind.Unspecified), "date.weekdayOnly")));   // January 1, 2023 was a Sunday
        return h.Mode switch
        {
            "only" => Phrase.Of("rule.hours.only", ("from", h.From), ("to", h.To), ("days", days)),
            "not" => Phrase.Of("rule.hours.not", ("from", h.From), ("to", h.To), ("days", days)),
            _ => Phrase.Of("rule.hours.any")
        };
    }

    /// <summary>A value with its unit (<see cref="IAlertMeasure.Unit"/>): "80%", "2 h".</summary>
    public static Phrase Value(double v, string unit) => (V(v), unit) switch
    {
        var (n, u) when u == "%" => Phrase.Of("rule.value.percent", ("number", n)),
        var (n, u) when u == "points" => Phrase.Of("rule.value.points", ("number", n)),
        var (n, u) when u == "h" => Phrase.Of("rule.value.hours", ("number", n)),
        var (n, u) when u == "min" => Phrase.Of("rule.value.minutes", ("number", n)),
        var (n, _) => Phrase.Raw(n)
    };

    private static Phrase Node(AlertNode n, bool top)
    {
        if (n.IsGroup)
        {
            var items = n.Items.Select(i => Node(i, false)).ToList();
            if (items.Count == 0)
            {
                return Phrase.Raw("");
            }

            var said = items.Aggregate((a, b) => n.All != null ? Phrase.Of("rule.says.and", ("first", a), ("then", b)) : Phrase.Of("rule.says.or", ("first", a), ("then", b)));
            return top || items.Count < 2 ? said : Phrase.Of("rule.says.group", ("conditions", said));
        }

        var m = AlertMeasures.Find(n.Measure);
        var unit = m?.Unit(n) ?? "";
        var above = n.Above is { Count: > 0 } a ? Phrase.Of("rule.says.atLeast", ("value", Values(a, unit))) : null;
        var below = n.Below is { Count: > 0 } b ? Phrase.Of("rule.says.under", ("value", Values(b, unit))) : null;
        if (n is { Measure: "overPace", Above: [0], Below: null or [] })
        {
            above = null;   // "over its pace by at least 0 points" is just "over its pace"
        }

        var bounds = above != null && below != null ? Phrase.Of("rule.says.and", ("first", above), ("then", below)) : above ?? below;
        var condition = bounds == null ? Phrase.Of("rule.says.overPace", ("window", Window(n.Window)))
            : Phrase.Of("rule.says.condition", ("window", Window(n.Window)), ("measure", m?.Label ?? Phrase.Raw(n.Measure ?? "")), ("value", bounds));
        return n.For is > 0 && m?.CanLast == true ? Phrase.Of("alert.now.for", ("reason", condition), ("minutes", n.For.Value)) : condition;
    }

    private static Phrase Values(List<double> values, string unit) =>
        values.Select(v => Value(v, unit)).Aggregate((a, b) => Phrase.Of("rule.says.then", ("first", a), ("then", b)));

    private static string V(double v) => v.ToString("0.##", _en);
}
