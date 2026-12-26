// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;

namespace AiStackprint.Services;

/// <summary>The measures that forecast, from the window's pace (<see cref="LimitPacing"/>, the recent pace of the pace chart).</summary>
public static partial class AlertMeasures
{
    /// <summary>When the window would be full if every short window from now were used in full; null: not before its reset, or not known.</summary>
    public static DateTime? FullAtShortPaceAt(AlertContext c, LimitWindow w) => FullAtShortPace.FullAt(c, w)?.Full;

    /// <summary>Hours between the time the window is full at the recent pace and its reset; 0 when it lasts to the reset.</summary>
    private sealed class FullBeforeReset : IAlertMeasure
    {
        public string Id => "fullBeforeReset";
        public Phrase Label => Phrase.Of("rule.measure.fullBeforeReset");
        public bool CanLast => false;

        public double? Value(AlertContext c, LimitWindow w, AlertNode n) =>
            c.Pace(w.Name) is { } p ? (p.FullAt is { } f && f < p.End ? (p.End - f).TotalHours : 0) : null;

        public Phrase Describe(AlertContext c, LimitWindow w, AlertNode n, double value) => c.Pace(w.Name) is { FullAt: { } f } && value > 0
            ? Phrase.Of("alert.now.fullBefore", ("window", LimitWords.Window(w.Name)), ("percent", N(w.UsedPercent)), ("time", LimitWords.Day(f)), ("span", LimitWords.Span(TimeSpan.FromHours(value))))
            : Phrase.Of("alert.now.lasts", ("window", LimitWords.Window(w.Name)), ("percent", N(w.UsedPercent)));

        public string Unit(AlertNode n) => "h";
    }

    /// <summary>Percent of the window used by its reset at the recent pace.</summary>
    private sealed class ForecastAtReset : IAlertMeasure
    {
        public string Id => "forecastAtReset";
        public Phrase Label => Phrase.Of("rule.measure.forecast");
        public bool CanLast => false;
        public double? Value(AlertContext c, LimitWindow w, AlertNode n) => c.Pace(w.Name) is { } p ? 100 - p.LeftAtReset : null;

        public Phrase Describe(AlertContext c, LimitWindow w, AlertNode n, double value) =>
            Phrase.Of("alert.now.forecast", ("window", LimitWords.Window(w.Name)), ("percent", N(w.UsedPercent)), ("forecast", N(value)), ("time", LimitWords.Day(w.ResetsAt!.Value)));

        public string Unit(AlertNode n) => "%";
    }

    /// <summary>
    /// Hours between the time the window would be full if every short window from now were used in full (the pace chart's 5-hour pace line) and its reset;
    /// 0 when even that does not fill it before the reset. Unknown until the short window's share of this one is known (<see cref="ShortPace.Share"/>).
    /// </summary>
    private sealed class FullAtShortPace : IAlertMeasure
    {
        public string Id => "fullAtShortPace";
        public Phrase Label => Phrase.Of("rule.measure.fullAtShortPace");
        public bool CanLast => false;

        public double? Value(AlertContext c, LimitWindow w, AlertNode n) => FullAt(c, w) is { } x ? (x.Full is { } f ? (x.End - f).TotalHours : 0) : null;

        /// <summary>When it would be full at the short-window pace (null: not before the reset), and the reset.</summary>
        public static (DateTime? Full, DateTime End)? FullAt(AlertContext c, LimitWindow w)
        {
            if (c.Pace(w.Name) is not { Short: { Share: { } share } sh } p || share <= 0 || LimitPacing.Length(sh.Name) is not { } length)
            {
                return null;
            }

            var remaining = 100 - p.Used;
            if (remaining <= 0)
            {
                return (c.Now, p.End);
            }

            var thisWindow = Math.Max(0, 100 - sh.Used) / 100 * share;   // what the rest of the current short window adds to this one
            var shortEnd = sh.End > c.Now ? sh.End : c.Now;
            var at = remaining <= thisWindow && thisWindow > 0
                ? c.Now + (shortEnd - c.Now) * (remaining / thisWindow)
                : shortEnd + length * ((remaining - thisWindow) / share);
            return (at < p.End ? at : null, p.End);
        }

        public Phrase Describe(AlertContext c, LimitWindow w, AlertNode n, double value)
        {
            var shortName = AlertRules.ShortName(c.Pace(w.Name));
            return FullAt(c, w) is { Full: { } f } && value > 0
                ? Phrase.Of("alert.now.shortPace", ("short", shortName), ("window", LimitWords.InText(w.Name)), ("time", LimitWords.Day(f)), ("span", LimitWords.Span(TimeSpan.FromHours(value))))
                : Phrase.Of("alert.now.shortPace.lasts", ("short", shortName), ("window", LimitWords.InText(w.Name)));
        }

        public string Unit(AlertNode n) => "h";
    }
}
