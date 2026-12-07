// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Globalization;

using AiStackprint.Services;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>The Value tab of the Models page: price against Artificial Analysis score (<see cref="ModelValue"/>), the best value and the models in your logs beside it.</summary>
internal partial class ModelsView
{
    private const int BestCount = 5, UsedDays = 30;

    private void FillValuePane()
    {
        _valuePane.Content = ValueCard();
    }

    private Control ValueCard()
    {
        const string title = "Price against score";
        if (!BenchmarksSection.Ready(x))
        {
            return Section("data_pie", title, Hint("This chart needs benchmark scores. They come from Artificial Analysis with your own free key, at most once a day; nothing about you is sent.",
                Btn("Turn on in Settings › Benchmarks", () => x.Go("Settings:Benchmarks"), true, "settings")));
        }

        var scores = BenchmarkStore.Load();
        if (scores.Count == 0)
        {
            var again = new ContentControl();
            return Section("data_pie", title, Hint(x.S.State.BenchmarkResult is { Length: > 0 } why ? "No benchmark scores yet. " + why : "No benchmark scores yet.",
                Btn("Download now", async () =>
                {
                    again.Content = Busy.Loading($"Asking {BenchmarkUpdate.Host}…");
                    await BenchmarksSection.Fetch(x);
                    x.Refresh();
                }, true, "arrow_sync"), again));
        }

        var host = new ContentControl();
        var defs = x.S.Defs.Where(d => x.ShownApps.Any(a => a.Id == d.Id)).ToList();
        var projects = x.S.Projects.ToList();
        var rows = _rows;
        var archive = x.Archive;
        Busy.Into(host, "Reading your logs…", ct => UsedModels(UsageReport.Compute(defs, projects, DateTime.Today.AddDays(1 - UsedDays), ct, archive)),
            used => Show(ModelValue.Build(rows, scores, used)));
        return Section("data_pie", title, host);
    }

    /// <summary>The catalog keys of the models in the logs of the last <see cref="UsedDays"/> days.</summary>
    private static HashSet<string> UsedModels(IEnumerable<AppUsage> usage) =>
        [.. usage.SelectMany(a => a.Result.Buckets).Select(b => b.Model).Distinct().Select(ModelCatalog.InfoKey).OfType<string>()];

    private Control Show(ValueMap map)
    {
        if (map.Points.Count == 0)
        {
            return Hint("No model has both a price and a score yet. Prices come from the model data (or your own), scores from Artificial Analysis.", null);
        }

        var order = map.Points.GroupBy(p => p.Provider).OrderByDescending(g => g.Count()).ThenBy(g => g.Key, StringComparer.Ordinal).Select(g => g.Key).ToList();
        int Slot(string provider) => (order.IndexOf(provider) % ChartSlots) + 1;
        var chart = new ValueChart(map, Slot, p => x.Go("Models:" + p.Key));
        var legend = new WrapPanel
        {
            Orientation = Avalonia.Layout.Orientation.Horizontal,
            Margin = new Thickness(Space.XXL, Space.S, 0, 0)
        };
        foreach (var p in order)
        {
            legend.Children.Add(Row(Dot(ChartKey(Slot(p))), Txt(ProviderName(p), TextSize.Small, false, Muted)).With(r => r.Margin = new Thickness(0, 0, Space.L, 0)));
        }

        if (map.Points.Any(p => p.Used))
        {
            legend.Children.Add(Row(UsedRing(), Txt($"in your logs, last {UsedDays} days", TextSize.Small, false, Muted)));
        }

        var side = new StackPanel
        {
            Spacing = Space.S,
            Width = Widths.LabelL * 1.5,
            Children = { Txt("Best value", TextSize.Body, true) }
        };
        side.Children.Add(Txt(map.HasLine ? "Points furthest above the dashed line: more score than their price predicts." : "Needs at least three models to draw the line.", TextSize.Caption, false, Muted));
        foreach (var p in ModelValue.Best(map, BestCount))
        {
            side.Children.Add(Line(p, ChartKey(Slot(p.Provider)), Text));
        }

        var mine = map.Points.Where(p => p.Used).OrderByDescending(p => p.Gap).ToList();
        if (mine.Count > 0)
        {
            side.Children.Add(Txt("Models you used", TextSize.Body, true).With(t => t.Margin = new Thickness(0, Space.L, 0, 0)));
            foreach (var p in mine)
            {
                side.Children.Add(Line(p, ChartKey(Slot(p.Provider)), p.Gap >= 0 ? Text : Muted));
            }
        }

        side.Children.Add(Txt("Price from the model data (3 input tokens to 1 output token; your own prices count), score from Artificial Analysis: an effort's best run. Pale points sit below the line. Click a point or a name to open the model in the Catalog.",
            TextSize.Caption, false, Muted).With(t => (t.MaxWidth, t.HorizontalAlignment) = (Widths.LabelL * 1.5, Avalonia.Layout.HorizontalAlignment.Left)));
        return new StackPanel
        {
            Orientation = Avalonia.Layout.Orientation.Horizontal,
            Spacing = Space.XXL,
            Children = { new StackPanel { Children = { chart, legend } }, side }
        };
    }

    private static Control UsedRing() => new Border
    {
        Width = Sizes.Dot + Space.S,
        Height = Sizes.Dot + Space.S,
        CornerRadius = new CornerRadius(Radius.Pill),
        BorderThickness = new Thickness(Stroke.Medium),
        Margin = new Thickness(0, 0, Space.S, 0)
    }.Themed(Border.BorderBrushProperty, Text);

    /// <summary>A row of a side list: a dot, the model, its price and how far it is above (or below) the line; a click opens it in the Catalog.</summary>
    private Control Line(ValuePoint p, string dot, string gapKey)
    {
        var gap = Txt($"{(p.Gap >= 0 ? "+" : "−")}{Math.Abs(p.Gap).ToString("0", CultureInfo.InvariantCulture)} pts", TextSize.Small, false, gapKey).With(t => (t.TextAlignment, t.MinWidth) = (TextAlignment.Right, Widths.WidgetLabel));
        var price = Txt(ValueChart.Money(p.Price), TextSize.Small, false, Muted).With(t => (t.TextAlignment, t.MinWidth) = (TextAlignment.Right, Widths.WidgetLabel));
        var row = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto,Auto"),
            ColumnSpacing = Space.M,
            Children = { Dot(dot), Txt(p.Key, TextSize.Small, true), price, gap }
        };
        for (var i = 0; i < row.Children.Count; i++)
        {
            Grid.SetColumn(row.Children[i], i);
        }

        var line = new Border
        {
            Child = row,
            Cursor = Hand,
            Background = Brushes.Transparent
        };
        ToolTip.SetTip(line, ValueChart.Tip(p, true));
        line.PointerReleased += (_, e) =>
        {
            if (e.InitialPressMouseButton == MouseButton.Left)
            {
                x.Go("Models:" + p.Key);
            }
        };
        return line.Keys(() => x.Go("Models:" + p.Key));
    }
}
