// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Globalization;

using AiStackprint.Models;

namespace AiStackprint.Services;

/// <summary>
/// What an alert rule's conditions can measure (<see cref="IAlertMeasure"/>); a new measure is a class here and a line in <see cref="All"/>, never a
/// <c>switch</c> in <see cref="AlertRules"/>. These read one reading; the ones that forecast are in <c>AlertMeasures.Pace.cs</c>.
/// </summary>
public static partial class AlertMeasures
{
    public static readonly IAlertMeasure[] All =
        [new Used(), new OverPace(), new FullIn(), new FullBeforeReset(), new ForecastAtReset(), new Elapsed(), new UntilReset(), new FullAtShortPace()];

    private static readonly CultureInfo _en = CultureInfo.InvariantCulture;

    /// <summary>"full in" looks at the rise of this many minutes of readings, and needs at least <see cref="_rateMin"/> of them.</summary>
    private static readonly TimeSpan _rateSpan = TimeSpan.FromMinutes(30), _rateMin = TimeSpan.FromMinutes(10), _sameReset = TimeSpan.FromHours(1);

    public static IAlertMeasure? Find(string? id) => All.FirstOrDefault(m => m.Id == id);

    /// <summary>The window's use now: 0 once its reset has passed with no new reading.</summary>
    private static double UsedNow(AlertContext c, LimitWindow w) => w.ResetsAt is { } r && r <= c.Now ? 0 : w.UsedPercent;

    /// <summary>Where the even pace (0 % at the start, 100 % at the reset) is now; null without a known length and reset.</summary>
    private static double? Even(AlertContext c, LimitWindow w) =>
        w.ResetsAt is { } r && LimitPacing.Length(w.Name) is { } l && r > c.Now ? Math.Clamp(100 * (1 - (r - c.Now) / l), 0, 100) : null;

    private static string N(double v) => v.ToString("0", _en);

    private sealed class Used : IAlertMeasure
    {
        public string Id => "used";
        public Phrase Label => Phrase.Of("rule.measure.used");
        public bool CanLast => true;
        public double? Value(AlertContext c, LimitWindow w, AlertNode n) => UsedNow(c, w);
        public Phrase Describe(AlertContext c, LimitWindow w, AlertNode n, double value) => Phrase.Of("alert.now.used", ("window", LimitWords.Window(w.Name)), ("percent", N(value)));
        public string Unit(AlertNode n) => "%";
    }

    private sealed class OverPace : IAlertMeasure
    {
        public string Id => "overPace";
        public Phrase Label => Phrase.Of("rule.measure.overPace");
        public bool CanLast => true;

        public double? Value(AlertContext c, LimitWindow w, AlertNode n)
        {
            if (Even(c, w) is not { } even)
            {
                return null;
            }

            var used = UsedNow(c, w);
            return n.Unit == "%" ? (even <= 0 ? null : (used / even - 1) * 100) : used - even;
        }

        public Phrase Describe(AlertContext c, LimitWindow w, AlertNode n, double value) => Phrase.Of("alert.now.pace", ("window", LimitWords.Window(w.Name)), ("percent", N(UsedNow(c, w))), ("pace", N(Even(c, w) ?? 0)));
        public string Unit(AlertNode n) => n.Unit == "%" ? "%" : "points";
    }

    /// <summary>Minutes until 100 % at the rise of the last 30 minutes of readings (of the same window); never full (infinity) while it does not rise.</summary>
    private sealed class FullIn : IAlertMeasure
    {
        public string Id => "fullIn";
        public Phrase Label => Phrase.Of("rule.measure.fullIn");
        public bool CanLast => true;

        public double? Value(AlertContext c, LimitWindow w, AlertNode n)
        {
            if (w.ResetsAt is not { } reset || reset <= c.Now)
            {
                return null;
            }

            if (w.UsedPercent >= 100)
            {
                return 0;
            }

            var first = c.Readings.Skip(c.IndexFrom(c.Now - _rateSpan))
                .Select(r => (r.At, W: r.Windows.FirstOrDefault(x => x.Name == w.Name && x.ResetsAt is { } y && (y - reset).Duration() < _sameReset)))
                .FirstOrDefault(r => r.W != null);
            if (first.W == null || c.Now - first.At < _rateMin)
            {
                return null;
            }

            var perMinute = (w.UsedPercent - first.W.UsedPercent) / (c.Now - first.At).TotalMinutes;
            return perMinute <= 0 ? double.PositiveInfinity : (100 - w.UsedPercent) / perMinute;
        }

        public Phrase Describe(AlertContext c, LimitWindow w, AlertNode n, double value) => double.IsPositiveInfinity(value)
            ? Phrase.Of("alert.now.notRising", ("window", LimitWords.Window(w.Name)), ("percent", N(w.UsedPercent)))
            : Phrase.Of("alert.now.fullIn", ("window", LimitWords.Window(w.Name)), ("percent", N(w.UsedPercent)), ("time", WidgetRows.Time(c.Now.AddMinutes(value))));

        public string Unit(AlertNode n) => "min";
    }

    /// <summary>Percent of the window passed, or hours since it started (<c>"unit": "h"</c>).</summary>
    private sealed class Elapsed : IAlertMeasure
    {
        public string Id => "elapsed";
        public Phrase Label => Phrase.Of("rule.measure.elapsed");
        public bool CanLast => false;

        public double? Value(AlertContext c, LimitWindow w, AlertNode n)
        {
            if (w.ResetsAt is not { } r || LimitPacing.Length(w.Name) is not { } l || r <= c.Now)
            {
                return null;
            }

            var gone = c.Now - (r - l);
            return n.Unit == "h" ? Math.Max(0, gone.TotalHours) : Math.Clamp(100 * gone / l, 0, 100);
        }

        public Phrase Describe(AlertContext c, LimitWindow w, AlertNode n, double value) => n.Unit == "h"
            ? Phrase.Of("alert.now.into", ("span", LimitWords.Span(TimeSpan.FromHours(value))), ("window", LimitWords.InText(w.Name)))
            : Phrase.Of("alert.now.passed", ("percent", N(value)), ("window", LimitWords.InText(w.Name)));

        public string Unit(AlertNode n) => n.Unit == "h" ? "h" : "%";
    }

    private sealed class UntilReset : IAlertMeasure
    {
        public string Id => "untilReset";
        public Phrase Label => Phrase.Of("rule.measure.untilReset");
        public bool CanLast => false;
        public double? Value(AlertContext c, LimitWindow w, AlertNode n) => w.ResetsAt is { } r && r > c.Now ? (r - c.Now).TotalHours : null;
        public Phrase Describe(AlertContext c, LimitWindow w, AlertNode n, double value) => Phrase.Of("alert.now.resets", ("window", LimitWords.Window(w.Name)), ("time", LimitWords.Day(w.ResetsAt!.Value)));
        public string Unit(AlertNode n) => "h";
    }
}
