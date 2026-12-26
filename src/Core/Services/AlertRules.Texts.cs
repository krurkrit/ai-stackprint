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
                Phrase.Of("alert.early.title", ("app", app), ("window", LimitWords.InText(p.Name))),
                Phrase.Of("alert.early.text", ("time", LimitWords.Day(full)), ("span", LimitWords.Span(p.End - full)), ("percent", PerDay(p))), false),
            "left" when Find(hit, "forecastAtReset") is { } f && ctx.Pace(f.Window.Name) is { } p => (AlertKind.UsageLeft,
                Phrase.Of("alert.left.title", ("app", app), ("window", LimitWords.InText(p.Name))),
                Phrase.Sentences(Gone(hit, p), Phrase.Of("alert.left.text", ("percent", N(f.Value)), ("time", LimitWords.Day(p.End)), ("day", PerDay(p)))), false),
            "left" when Find(hit, "fullAtShortPace") is { } f => (AlertKind.UsageLeft, Phrase.Of("alert.room.title", ("app", app)), Room(ctx, f), false),
            _ => (AlertKind.Rule, Title(Phrase.Raw(app), rule, Phrase.Of("rule.alert")), Generic(ctx, hit), true)
        };
        return new(kind, key, appId, title, text, pause, string.IsNullOrWhiteSpace(rule.Note) ? null : rule.Note.Trim(), !rule.Sound);
    }

    /// <summary>A rule's name, or null when it has none: a rule that came with the app is named in the language on screen until the user names it.</summary>
    public static Phrase? Named(AlertRule rule)
    {
        var own = rule.Id switch
        {
            "short" => Phrase.Of("alert.default.short"),
            "early" => Phrase.Of("alert.default.early"),
            "left" => Phrase.Of("alert.default.left"),
            "reset" => Phrase.Of("limits.resets"),
            "instructions" => Phrase.Of("alert.instructions"),
            _ => null
        };
        return own?.English == rule.Name ? own : rule.Name.Length > 0 ? Phrase.Raw(rule.Name) : null;
    }

    /// <summary>"{app or project}: {the rule's name}", or <paramref name="unnamed"/> for a rule without one.</summary>
    internal static Phrase Title(Phrase about, AlertRule rule, Phrase unnamed) => Phrase.Of("alert.title", ("about", about), ("rule", Named(rule) ?? unnamed));

    /// <summary>The short window's name inside a sentence.</summary>
    internal static Phrase ShortName(LimitPace? pace) => pace?.Short is { } s ? LimitWords.InText(s.Name) : Phrase.Of("alert.short");

    private static (AlertKind, Phrase, Phrase, bool) Short(string app, AlertContext ctx, Reason used, Reason? longFull)
    {
        var w = used.Window;
        var reset = w.ResetsAt!.Value;
        var full = ctx.Window("long") is { } l && ctx.Pace(l.Name)?.Short is { } sh && sh.Name == w.Name && sh.FullAt is { } f && f < reset ? f : (DateTime?)null;
        var text = Phrase.Sentences(
            full is { } at ? Phrase.Of("alert.short.full", ("time", WidgetRows.Time(at))) : null,
            Phrase.Of("alert.short.resets", ("time", WidgetRows.Time(reset))),
            longFull is { Value: > 0 } lf && ctx.Pace(lf.Window.Name) is { FullAt: { } lfAt } lp
                ? Phrase.Of("alert.short.long", ("window", LimitWords.InText(lp.Name)), ("time", LimitWords.Day(lfAt)), ("span", LimitWords.Span(lp.End - lfAt)))
                : null);
        return (AlertKind.ShortNearlyFull, Phrase.Of("alert.short.title", ("app", app), ("window", LimitWords.InText(w.Name)), ("percent", N(used.Value))), text, true);
    }

    private static Alert ResetAlert(AlertRule rule, string appId, string app, LimitWindow w, LimitWindow before, DateTime oldReset)
    {
        var (used, next) = (N(before.UsedPercent), LimitWords.Day(w.ResetsAt!.Value));
        return new(AlertKind.Reset, $"rule|{rule.Id}|{appId}|reset|{Hour(oldReset)}", appId, Phrase.Of("alert.reset.title", ("app", app), ("window", LimitWords.InText(w.Name))),
            LimitWords.IsWeekly(w.Name) ? Phrase.Of("alert.reset.week", ("percent", used), ("time", next)) : Phrase.Of("alert.reset.window", ("percent", used), ("time", next)), false,
            string.IsNullOrWhiteSpace(rule.Note) ? null : rule.Note.Trim(), !rule.Sound);
    }

    /// <summary>"30% of the week has passed." from the branch's elapsed condition, if it has one.</summary>
    private static Phrase? Gone(Hit hit, LimitPace p) => Find(hit, "elapsed") is not { Node.Unit: not "h" } e ? null
        : LimitWords.IsWeekly(p.Name) ? Phrase.Of("alert.left.week", ("percent", N(e.Value)))
        : Phrase.Of("alert.left.window", ("percent", N(e.Value)), ("window", LimitWords.InText(p.Name)));

    private static Phrase Room(AlertContext ctx, Reason r)
    {
        var (shortName, name) = (ShortName(ctx.Pace(r.Window.Name)), LimitWords.InText(r.Window.Name));
        return r.Value > 0 && AlertMeasures.FullAtShortPaceAt(ctx, r.Window) is { } f
            ? Phrase.Of("alert.room.reached", ("short", shortName), ("window", name), ("time", LimitWords.Day(f)), ("span", LimitWords.Span(TimeSpan.FromHours(r.Value))))
            : Phrase.Of("alert.room.lasts", ("short", shortName), ("window", name));
    }

    /// <summary>Each true condition in words, joined: "5-hour 74% (pace 49%) for 6 min; Weekly 87%, full about 14:12 at this rate."</summary>
    private static Phrase Generic(AlertContext ctx, Hit hit)
    {
        if (hit.Why.Count == 0)
        {
            return Phrase.Raw("");
        }

        return Phrase.Of("alert.because", ("reasons", Phrase.Reasons([.. hit.Why.Select(r => r.Measure.Describe(ctx, r.Window, r.Node, r.Value) is var said && r.Node.For is > 0 && r.Measure.CanLast
            ? Phrase.Of("alert.now.for", ("reason", said), ("minutes", r.Node.For.Value)) : said)])));
    }

    private static Reason? Find(Hit hit, string measure) => hit.Why.FirstOrDefault(r => r.Measure.Id == measure);

    private static string N(double v) => Math.Round(v).ToString("0", _en);

    private static string PerDay(LimitPace p) => p.PerDayToLast.ToString("0.0", _en);
}
