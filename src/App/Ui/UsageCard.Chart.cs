// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

using Avalonia;
using Avalonia.Controls;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

internal partial class UsageCard
{
    private static string[] CostNames => [T.Get("usage.estimatedCost")];

    private static string[] TokenNames => [T.Get("usage.input"), T.Get("usage.output"), T.Get("usage.cacheWrite"), T.Get("usage.cacheRead")];

    /// <summary>Per-day bars, stacked by token type (or one bar of cost). At most the last 90 days; gaps are empty days.</summary>
    private Control Chart(List<UsageBucket> b, bool cost, bool priced, bool reads, bool writes, out Control legend)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        var first = prefs.Days == 0 ? b.Min(v => v.Day) : DateOnly.FromDateTime(_since);
        if (today.DayNumber - first.DayNumber > 89)
        {
            first = today.AddDays(-89);
        }

        var byDay = b.Where(v => v.Day >= first).GroupBy(v => v.Day).ToDictionary(g => g.Key, g => g.ToList());
        var keep = cost ? new[] { true } : [true, true, writes, reads];
        var shown = b.Where(v => v.Day >= first).ToList();
        // The token type with the most in this period comes first, in color 1: the legend and the stack read in the palette's order
        var totals = new double[] { shown.Sum(v => v.Input), shown.Sum(v => v.Output), shown.Sum(v => v.CacheWrite), shown.Sum(v => v.CacheRead) };
        var order = Enumerable.Range(0, keep.Length).Where(k => keep[k]).OrderByDescending(k => cost ? 0 : totals[k]).ToArray();
        var keys = order.Select((_, n) => ChartKey(n + 1)).ToArray();
        var names = order.Select(k => (cost ? CostNames : TokenNames)[k]).ToArray();
        legend = new WrapPanel { Children = { } };
        for (var k = 0; k < names.Length; k++)
        {
            ((WrapPanel)legend).Children.Add(DotText(names[k], keys[k]).With(s => s.Margin = new Thickness(0, 0, Space.XL, 0)));
        }

        var bars = new List<(DateOnly Day, double[] Parts, string Tip)>();
        var kept = new HashSet<DateOnly>();
        for (var d = first; d <= today; d = d.AddDays(1))
        {
            var list = byDay.GetValueOrDefault(d) ?? [];
            long i = list.Sum(v => v.Input), o = list.Sum(v => v.Output), w = list.Sum(v => v.CacheWrite), c = list.Sum(v => v.CacheRead);
            var money = list.Sum(v => ModelCatalog.Cost(v) ?? 0m);
            var values = cost ? new[] { (double)money } : [i, o, w, c];
            var parts = order.Select(k => values[k]).ToArray();
            var isKept = _last?.Archived?.Contains(d) == true;
            if (isKept)
            {
                kept.Add(d);
            }

            bars.Add((d, parts, $"{d:yyyy-MM-dd}\n" + T.Get("usage.day", ("input", Fmt(i)), ("output", Fmt(o))) + "\n" + (writes ? T.Get("usage.day.write", ("tokens", Fmt(w))) + " · " : "") + T.Get("usage.day.read", ("tokens", Fmt(c)))
                + (priced ? "\n" + T.Get("usage.day.cost", ("cost", Money(money))) : "") + (isKept ? "\n" + DayBars.KeptTip : "")));
        }
        var max = bars.Max(v => v.Parts.Sum());
        if (max <= 0)
        {
            return Txt(!cost ? T.Get("usage.noTokens") : T.Get("usage.noPrices"), TextSize.Description, false, Muted);
        }

        return kept.Count == 0 ? DayBars.Build(bars, keys, cost) : new StackPanel
        {
            Spacing = Space.S,
            Children = { DayBars.Build(bars, keys, cost, kept), Txt(DayBars.KeptNote, TextSize.Description, false, Muted) }
        };
    }

    /// <summary>Limits the app reports (Codex) and use in the last 5 hours / 7 days / current 5-hour block (all apps with usage logs).</summary>
    private StackPanel Limits()
    {
        var live = _live;
        if (live == null)
        {
            return new StackPanel();
        }

        var sp = new StackPanel { Spacing = Space.M };
        // Apps with live limits show them in the Plan & limits card above
        var limits = LimitsView.Has(def) ? [] : live.Limits;
        sp.Children.Add(Title(limits.Count > 0 ? T.Get("usage.limits") : T.Get("usage.recent"), TextSize.Body));
        foreach (var l in limits)
        {
            var stale = l.ResetsAt < DateTime.Now;   // window already reset: the reading is old
            var pct = stale ? 0 : Math.Clamp(l.UsedPercent, 0, 100);
            var bar = new Grid
            {
                Height = Sizes.BarThin,
                ColumnDefinitions = []
            };
            bar.ColumnDefinitions.Add(new ColumnDefinition(Math.Max(pct, 0.001), GridUnitType.Star));
            bar.ColumnDefinitions.Add(new ColumnDefinition(Math.Max(100 - pct, 0.001), GridUnitType.Star));
            var fill = new Border { CornerRadius = new CornerRadius(Radius.S) }.Themed(Border.BackgroundProperty, pct >= 90 ? ErrorMark : pct >= 75 ? WarningMark : Accent);
            var rest = new Border { CornerRadius = new CornerRadius(Radius.S) }.Themed(Border.BackgroundProperty, Subtle);
            Grid.SetColumn(rest, 1);
            bar.Children.Add(fill);
            bar.Children.Add(rest);
            sp.Children.Add(new StackPanel
            {
                Spacing = Space.XS,
                Children =
                {
                    Row(Txt(T.Get("usage.limit", ("window", LimitNames.Window(l.Name))), TextSize.Badge, true), Txt(stale ? T.Get("usage.limit.reset") : T.Get("usage.limit.used", ("percent", l.UsedPercent.ToString("0.#")), ("time", Reset(l.ResetsAt))), TextSize.Description, false, Muted)),
                    bar
                }
            });
        }
        static string Win(WindowUse w) => T.Get("usage.window", ("tokens", Fmt(w.Tokens)), ("count", w.Messages)) + (w.Cost is { } c ? " · " + Money(c) : "");
        var rows = new List<Control>
        {
            Txt(T.Get("usage.last5h", ("use", Win(live.Last5h))), TextSize.Description), Txt(T.Get("usage.last7d", ("use", Win(live.Last7d))), TextSize.Description)
        };
        if (live.Block != null && live.BlockStart is { } bs)
        {
            rows.Add(Txt(T.Get("usage.block", ("use", Win(live.Block)), ("start", bs.ToString("HH:mm")), ("end", bs.AddHours(5).ToString("HH:mm"))), TextSize.Description));
        }

        foreach (var r in rows)
        {
            sp.Children.Add(r);
        }

        sp.Children.Add(Txt(limits.Count > 0 ? T.Get("usage.limits.note")
            : T.Get("usage.block.note"), TextSize.Description, false, Muted));
        return sp;
    }

    private static string Reset(DateTime t) => t.Date == DateTime.Today ? t.ToString("HH:mm") : T.Date(t, "date.weekdayTimeOnly");

    private static decimal? CostOf(IEnumerable<UsageBucket> g)
    {
        decimal sum = 0;
        var any = false;
        foreach (var v in g)
        {
            if (ModelCatalog.Cost(v) is { } c)
            {
                sum += c;
                any = true;
            }
        }

        return any ? sum : null;
    }

    internal static Border Stat(string label, string value) =>
        new Border
        {
            CornerRadius = new CornerRadius(Radius.L),
            Padding = new Thickness(Space.XL, Space.L),
            MinWidth = Widths.FieldS,
            Child = new StackPanel
            {
                Spacing = Space.XXS,
                Children = { Title(value, TextSize.Title).With(t => Quiet(t, value)), Txt(label, TextSize.Description, false, Muted) }
            }
        }
            .Themed(Border.BackgroundProperty, Subtle);

    /// <summary>1.2K / 3.4M / 5.6B.</summary>
    /// <summary>"1.2M tokens · $4.20", without the cost when it is not known.</summary>
    internal static string TokensCost(long tokens, decimal? cost) =>
        cost is { } c ? T.Get("common.tokensCost", ("tokens", Fmt(tokens)), ("cost", Money(c))) : T.Get("common.tokens", ("tokens", Fmt(tokens)));

    internal static string Fmt(long n) => n switch
    {
        >= 1_000_000_000 => (n / 1e9).ToString("0.##", System.Globalization.CultureInfo.InvariantCulture) + "B",
        >= 1_000_000 => (n / 1e6).ToString("0.##", System.Globalization.CultureInfo.InvariantCulture) + "M",
        >= 1_000 => (n / 1e3).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) + "K",
        _ => n.ToString()
    };

    /// <summary>A logged model name, with the model-data entry its price comes from when that differs ("priced as …"); no price says so.</summary>
    internal static Control ModelName(string name)
    {
        var key = ModelCatalog.PricedAs(name);
        var note = key == null ? T.Get("usage.model.noPrice") : !string.Equals(key, name, StringComparison.OrdinalIgnoreCase) ? T.Get("usage.model.pricedAs", ("model", key)) : null;
        var t = Txt(name, TextSize.Badge, true);
        ToolTip.SetTip(t, T.Get("usage.model.open"));
        return note == null ? t : new StackPanel { Children = { t, Txt(note, TextSize.Description, false, Muted) } };
    }

    /// <summary>The Models page with this model's entry (the one it is priced as), or adding it when it has none.</summary>
    internal static string ModelRoute(string name) => "Models:" + (ModelCatalog.PricedAs(name) ?? name.ToLowerInvariant());

    internal static string Money(decimal d) => "$" + d.ToString(d < 100 ? "N2" : "N0", System.Globalization.CultureInfo.InvariantCulture);
}
