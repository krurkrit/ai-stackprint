// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Globalization;

using AiStackprint.Models;

namespace AiStackprint.Services;

/// <summary>An alert rule read back as one sentence for the settings page: "Short window used at least 80%, 95% and Long window … (A or (B and C))".</summary>
public static class AlertRuleText
{
    private static readonly CultureInfo _en = CultureInfo.InvariantCulture;

    public static string Sentence(AlertRule r)
    {
        if (r.Event == AlertRuleCheck.ResetsEvent)
        {
            return $"When the {Window(r.Window).ToLowerInvariant()} resets";
        }

        if (r.Event == AlertRuleCheck.SignInEvent)
        {
            return r.App == AlertRules.AllApps ? "When an app needs sign-in again" : "When it needs sign-in again";
        }

        if (r.Event == AlertRuleCheck.InstructionsEvent)
        {
            return $"When a project's instruction files reach {r.Percent ?? AlertRuleCheck.DefaultPercent}% of an app's limit";
        }

        if (r.Event == AlertRuleCheck.SpendEvent)
        {
            var apps = r.App == AlertRules.AllApps ? " of all apps together" : "";
            return $"When the estimated cost{apps} this {SpendAlerts.PeriodName(r.Window)} {(r.Project == null ? "" : $"in {r.Project} ")}reaches {SpendAlerts.Money(r.Amount ?? AlertRuleCheck.DefaultAmount)}";
        }

        return r.If is { } n ? "When " + Node(n, true) : "";
    }

    /// <summary>"Short window", "Long window", or the window's own name.</summary>
    public static string Window(string? name) => name switch
    {
        "short" => "Short window",
        null or "long" => "Long window",
        _ => name
    };

    /// <summary>The active hours in words: "any time", "not between 22:00 and 08:00, every day".</summary>
    public static string Hours(AlertHours h)
    {
        var days = h.Days.Count == 0 || h.Days.Count == 7 ? "every day"
            : h.Days.Order().SequenceEqual([1, 2, 3, 4, 5]) ? "weekdays"
            : h.Days.Order().SequenceEqual([0, 6]) ? "weekends"
            : string.Join(", ", h.Days.Order().Select(d => ((DayOfWeek)d).ToString()[..3]));
        return h.Mode switch
        {
            "only" => $"only between {h.From} and {h.To}, {days}",
            "not" => $"not between {h.From} and {h.To}, {days}",
            _ => "any time"
        };
    }

    private static string Node(AlertNode n, bool top)
    {
        if (n.IsGroup)
        {
            var text = string.Join(n.All != null ? " and " : " or ", n.Items.Select(i => Node(i, false)));
            return top || n.Items.Count < 2 ? text : $"({text})";
        }

        var m = AlertMeasures.Find(n.Measure);
        var unit = m?.Unit(n) ?? "";
        var parts = new List<string>();
        if (n.Above is { Count: > 0 } a)
        {
            parts.Add("at least " + string.Join(", then ", a.Select(v => V(v) + unit)));
        }

        if (n.Below is { Count: > 0 } b)
        {
            parts.Add("under " + string.Join(", then ", b.Select(v => V(v) + unit)));
        }

        if (n is { Measure: "overPace", Above: [0], Below: null or [] })
        {
            parts = [];   // "over its pace by at least 0 points" is just "over its pace"
        }

        var lasts = n.For is > 0 && m?.CanLast == true ? $" for {n.For} min" : "";
        var what = parts.Count == 0 ? "over its pace" : $"{m?.Label ?? n.Measure} {string.Join(" and ", parts)}";
        return $"{Window(n.Window)} {what}{lasts}";
    }

    private static string V(double v) => v.ToString("0.##", _en);
}
