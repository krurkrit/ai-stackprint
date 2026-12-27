// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using AiStackprint.Services;

using Avalonia;
using Avalonia.Controls;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>
/// "Use by day": how often what a page lists was used in the period (a bar per day, the most used in their own colors), with totals. The same card on an
/// item's own page has a color per project. Its period is one choice for every page (<see cref="UiState.UseDays"/>).
/// </summary>
internal static class UseCard
{
    /// <summary>One part of the bars: its name and its uses (or milliseconds) per day.</summary>
    /// <param name="Key">Its color, when it means something (failed); null: by rank.</param>
    internal sealed record Series(string Name, long[] Days, string? Key = null);

    /// <summary>The card in its frame; a small spinner while the logs are read again.</summary>
    public static Control Framed(Ctx x, Control body, params Control[] actions) =>
        Section("data_bar", T.Get("uses.byDay"), body, x.Uses.Reading ? [Busy.Spinner(), .. actions] : actions);

    /// <summary>The logs of none of the apps say what was used.</summary>
    public static Control Unknown(Ctx x) => Framed(x, Txt(T.Get("uses.unknown"), TextSize.Description, false, Muted));

    /// <summary>The card of a list page: a color per row, and how many rows were used, not used or not known.</summary>
    /// <param name="labels">The names of the first three totals: all uses, the rows used, the rows not used.</param>
    public static Control List(Ctx x, (string Total, string Used, string NotUsed) labels, IReadOnlyList<(string Name, string App, UseHistory Use)> rows, Action changed)
    {
        if (rows.All(r => !r.Use.Known))
        {
            return Unknown(x);
        }

        var from = UseCells.From(x);
        var today = UseCells.Today;
        var named = rows.GroupBy(r => r.Name, StringComparer.OrdinalIgnoreCase).Where(g => g.Select(r => r.App).Distinct().Skip(1).Any()).Select(g => g.Key).ToHashSet(StringComparer.OrdinalIgnoreCase);
        // what is listed twice for one app (the same name in two folders) has the same uses in both rows: they count once
        var series = rows.Where(r => r.Use.Uses.Count > 0).DistinctBy(r => (r.App, r.Name, r.Use.Uses[0]))
            .Select(r => new Series(named.Contains(r.Name) ? $"{r.Name} · {r.App}" : r.Name, r.Use.PerDay(from, today))).ToList();
        var kinds = rows.CountBy(r => UseCells.UsedIn(r.Use, from)).ToDictionary();
        string Tile(string kind) => kinds.GetValueOrDefault(kind).ToString("N0");
        return Framed(x, Body(x, changed,
            [(labels.Total, series.Sum(s => s.Days.Sum()).ToString("N0")), (labels.Used, Tile(UseCells.Used)), (labels.NotUsed, Tile(UseCells.NotUsed)), (T.Get("uses.notKnown"), Tile(UseCells.NotKnown))],
            series, x.Uses.Kept(null), today, rows.Any(r => r.Use is { Estimate: true, Uses.Count: > 0 })));
    }

    /// <summary>The first day of the period that ends <paramref name="today"/>.</summary>
    public static DateOnly First(DateOnly today, int days) => today.AddDays(1 - days);

    /// <summary>"209", or "about 39" where a use is worked out from an opened file.</summary>
    public static string Number(int n, bool estimate) => estimate && n > 0 ? T.Get("uses.about", ("number", n.ToString("N0"))) : n.ToString("N0");

    /// <summary>"Today", "Yesterday", "12 days ago".</summary>
    public static string Ago(DateOnly day, DateOnly today) => (today.DayNumber - day.DayNumber) switch
    {
        <= 0 => T.Get("date.today"),
        1 => T.Get("date.yesterday"),
        var n => T.Get("uses.daysAgo", ("count", n))
    };

    /// <summary>90, 30 or 7 days: the choice is remembered.</summary>
    public static Control Period(Ctx x, Action changed) =>
        Segmented(new[] { 90, 30, 7 }.Select(n => (T.Get("common.days", ("count", n)), n.ToString(System.Globalization.CultureInfo.InvariantCulture))), x.S.State.UseDays.ToString(System.Globalization.CultureInfo.InvariantCulture), v =>
        {
            x.S.State.UseDays = int.Parse(v, System.Globalization.CultureInfo.InvariantCulture);
            StateStore.Save(x.S.State);
            changed();
        });

    /// <param name="tiles">The totals: label and value.</param>
    /// <param name="series">In any order: the largest gets color 1, those past the last color are "Other".</param>
    /// <param name="kept">Days the app deleted its logs of.</param>
    /// <param name="view">Another switch, after the period.</param>
    /// <param name="time">The days are milliseconds.</param>
    public static StackPanel Body(Ctx x, Action changed, IEnumerable<(string Label, string Value)> tiles, IReadOnlyList<Series> series, IReadOnlySet<DateOnly> kept, DateOnly today, bool estimate, Control? view = null, bool time = false)
    {
        var days = x.S.State.UseDays;
        var ranked = RankKeys([.. series.Select(s => (double)s.Days.Sum())]);
        var keys = series.Select((s, i) => s.Key ?? ranked[i]).ToList();
        var used = Enumerable.Range(0, series.Count).Where(i => series[i].Days.Any(n => n > 0)).OrderByDescending(i => series[i].Days.Sum()).ToList();
        var own = used.Where(i => keys[i] != Muted).ToList();
        var other = used.Except(own).ToList();
        string[] colors = [.. own.Select(i => keys[i]), .. other.Count > 0 ? [Muted] : Array.Empty<string>()];

        var legend = new WrapPanel();
        foreach (var (name, key) in own.Select(i => series[i].Name).Append(T.Get("uses.other")).Zip(colors))
        {
            legend.Children.Add(DotText(name, key).With(s => s.Margin = new Thickness(0, 0, Space.XL, 0)));
        }

        var row = new WrapPanel();
        foreach (var (label, value) in tiles)
        {
            row.Children.Add(UsageCard.Stat(label, value).With(s => s.Margin = new Thickness(0, 0, Space.L, 0)));
        }

        var body = new StackPanel { Spacing = Space.L, Children = { LegendRow(legend, view == null ? Period(x, changed) : new StackPanel { Orientation = Avalonia.Layout.Orientation.Horizontal, Spacing = Space.L, Children = { Period(x, changed), view } }), row } };
        if (used.Count == 0)
        {
            body.Children.Add(Txt(T.Get("uses.none"), TextSize.Description, false, Muted));
            return body;
        }

        var first = First(today, days);
        string Value(long n) => time ? UseTimes.Text(n) : n.ToString("N0");
        var unit = time ? UseTimes.Unit(Enumerable.Range(0, days).Max(d => series.Sum(s => s.Days[d]))) : (Ms: 1, Text: "");
        var bars = Enumerable.Range(0, days).Select(d =>
        {
            var lines = own.Where(i => series[i].Days[d] > 0).Select(i => $"{series[i].Name} {Value(series[i].Days[d])}").ToList();
            var rest = other.Sum(i => series[i].Days[d]);
            if (rest > 0)
            {
                lines.Add($"{T.Get("uses.other")} {Value(rest)}");
            }

            if (lines.Count == 0)
            {
                lines.Add(T.Get("uses.none.day"));
            }

            var day = first.AddDays(d);
            if (kept.Contains(day))
            {
                lines.Add(DayBars.KeptTip);
            }

            double[] parts = [.. own.Select(i => series[i].Days[d] / unit.Ms), .. other.Count > 0 ? [rest / unit.Ms] : Array.Empty<double>()];
            return (day, parts, $"{day:yyyy-MM-dd}\n" + string.Join("\n", lines));
        }).ToList();
        body.Children.Add(DayBars.Build(bars, colors, archived: kept, unit: unit.Text));
        if (bars.Exists(b => kept.Contains(b.day)))
        {
            body.Children.Add(Txt(DayBars.KeptNote, TextSize.Description, false, Muted));
        }

        if (estimate)
        {
            body.Children.Add(Txt(T.Get("uses.estimate"), TextSize.Description, false, Muted));
        }

        return body;
    }
}
