// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;

namespace AiStackprint.Services;

/// <summary>
/// The alert's title and text. The default rules (by id: short, early, left, reset) have their own wording; any other rule is titled
/// "{App}: {its name}" and says the value of each condition that made it true.
/// </summary>
public sealed partial class AlertRules
{
    private static Alert Make(AlertRule rule, string appId, string app, AlertContext ctx, Hit hit, string key)
    {
        var (kind, title, text, pause) = (rule.Overrides ?? rule.Id) switch
        {
            "short" when Find(hit, "used") is { } u => Short(app, ctx, u, Find(hit, "fullBeforeReset")),
            "early" when Find(hit, "fullBeforeReset") is { } f && ctx.Pace(f.Window.Name) is { FullAt: { } full } p => (AlertKind.RunsOutEarly,
                $"{app}: {WidgetRows.Lower(p.Name)} limit runs out early",
                $"At this pace it's reached {WidgetRows.Day(full)}, {Span(p.End - full)} before the reset. Slow to {PerDay(p)}% a day to last.", false),
            "left" when Find(hit, "forecastAtReset") is { } f && ctx.Pace(f.Window.Name) is { } p => (AlertKind.UsageLeft,
                $"{app}: {WidgetRows.Lower(p.Name)} limit under-used",
                $"{Gone(hit, p)}At this pace about {N(f.Value)}% is used by {WidgetRows.Day(p.End)}; you can use about {PerDay(p)}% a day.", false),
            "left" when Find(hit, "fullAtShortPace") is { } f => (AlertKind.UsageLeft, $"{app}: room to use more", Room(ctx, f), false),
            _ => (AlertKind.Rule, $"{app}: {(rule.Name.Length > 0 ? rule.Name : "alert")}", Generic(ctx, hit), true)
        };
        return new(kind, key, appId, title, text, pause, string.IsNullOrWhiteSpace(rule.Note) ? null : rule.Note.Trim(), !rule.Sound);
    }

    private static (AlertKind, string, string, bool) Short(string app, AlertContext ctx, Reason used, Reason? longFull)
    {
        var w = used.Window;
        var reset = w.ResetsAt!.Value;
        var full = ctx.Window("long") is { } l && ctx.Pace(l.Name)?.Short is { } sh && sh.Name == w.Name && sh.FullAt is { } f && f < reset ? f : (DateTime?)null;
        var text = (full is { } at ? $"Full about {WidgetRows.Time(at)} at this pace. " : "") + $"It resets at {WidgetRows.Time(reset)}.";
        if (longFull is { Value: > 0 } lf && ctx.Pace(lf.Window.Name) is { FullAt: { } lfAt } lp)
        {
            text += $" At this pace the {WidgetRows.Lower(lp.Name)} limit is reached {WidgetRows.Day(lfAt)}, {Span(lp.End - lfAt)} before its reset.";
        }

        return (AlertKind.ShortNearlyFull, $"{app}: {w.Name} limit at {N(used.Value)}%", text, true);
    }

    private static Alert ResetAlert(AlertRule rule, string appId, string app, LimitWindow w, LimitWindow before, DateTime oldReset)
    {
        var name = WidgetRows.Lower(w.Name);
        var last = w.Name.StartsWith("Weekly", StringComparison.Ordinal) ? "last week" : "in the last window";
        return new(AlertKind.Reset, $"rule|{rule.Id}|{appId}|reset|{Hour(oldReset)}", appId, $"{app}: {name} limit reset",
            $"You used {N(before.UsedPercent)}% {last}. Next reset {WidgetRows.Day(w.ResetsAt!.Value)}.", false,
            string.IsNullOrWhiteSpace(rule.Note) ? null : rule.Note.Trim(), !rule.Sound);
    }

    /// <summary>"30% of the week has passed. " from the branch's elapsed condition, if it has one.</summary>
    private static string Gone(Hit hit, LimitPace p) => Find(hit, "elapsed") is { Node.Unit: not "h" } e
        ? $"{N(e.Value)}% of the {(p.Name.StartsWith("Weekly", StringComparison.Ordinal) ? "week" : WidgetRows.Lower(p.Name) + " window")} has passed. "
        : "";

    private static string Room(AlertContext ctx, Reason r)
    {
        var shortName = ctx.Pace(r.Window.Name)?.Short?.Name ?? "short";
        var name = WidgetRows.Lower(r.Window.Name);
        return r.Value > 0 && AlertMeasures.FullAtShortPaceAt(ctx, r.Window) is { } f
            ? $"Using every {shortName} window in full, the {name} limit is reached {WidgetRows.Day(f)}, {Span(TimeSpan.FromHours(r.Value))} before its reset."
            : $"Even using every {shortName} window in full, the {name} limit is not reached before its reset.";
    }

    /// <summary>Each true condition in words, joined: "5-hour 74% (pace 49%) for 6 min; Weekly 87%, full about 14:12 at this rate."</summary>
    private static string Generic(AlertContext ctx, Hit hit)
    {
        var parts = hit.Why.Select(r => r.Measure.Describe(ctx, r.Window, r.Node, r.Value) + (r.Node.For is > 0 && r.Measure.CanLast ? $" for {r.Node.For} min" : "")).ToList();
        var text = string.Join("; ", parts);
        return text.Length == 0 ? "" : char.ToUpperInvariant(text[0]) + text[1..] + ".";
    }

    private static Reason? Find(Hit hit, string measure) => hit.Why.FirstOrDefault(r => r.Measure.Id == measure);

    private static string N(double v) => Math.Round(v).ToString("0", _en);

    private static string PerDay(LimitPace p) => p.PerDayToLast.ToString("0.0", _en);
}
