// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

using Avalonia;
using Avalonia.Controls;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>The Value tab of the Models page: Artificial Analysis score against cost per task (<see cref="ModelValue"/>), tables of the models on the Pareto line and those in your logs below it.</summary>
internal partial class ModelsView
{
    private const int UsedDays = 30;

    private void FillValuePane()
    {
        _valuePane.Content = ValueCard();
    }

    private Control ValueCard()
    {
        const string title = "Score against cost per task";
        if (!BenchmarksSection.Ready(x))
        {
            return Section("data_pie", title, Hint("Needs benchmark scores (free key). Nothing about you is sent.",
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
            return Hint("No model has both a score and a cost per task yet. Try Refresh now in Settings › Benchmarks.", null);
        }

        // One color order for Value and Providers (Providers.Order), so a provider keeps its color; the legend lists the ones in this chart
        var all = Providers.Order(ModelCatalog.Load());
        int Slot(string provider) => all.IndexOf(provider.ToLowerInvariant()) is var i and >= 0 ? i + 1 : all.Count + 1;   // past the palette: muted "Other", never a color twice
        var order = map.Points.Select(p => p.Provider).Distinct().OrderBy(Slot).ToList();
        var chart = new ValueChart(map, Slot, p => OpenInCatalog(p.Key!));
        // Picks from an earlier download that name nothing here would leave an empty chart: then the best run of each model
        if (x.S.State.ValueRuns is { } saved && (saved.Count == 0 || map.Points.Any(p => saved.Contains(p.Name))))
        {
            chart.Picked = saved.ToHashSet();
        }

        var count = new TextBlock { VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center };
        void Count() => count.Text = $"{map.Points.Count(p => chart.Picked.Contains(p.Name))} of {map.Points.Count} runs";
        Count();
        var picker = Btn("", async () =>
        {
            if (await Dialogs.ValueRuns(x.Owner, map, chart.Picked) is { } pick)
            {
                chart.Picked = pick.Names ?? map.BestRuns();
                x.S.State.ValueRuns = pick.Names?.Order(StringComparer.Ordinal).ToList();
                _save(x.S.State);
                Count();
            }
        }).With(b => b.Content = Row(count, Icon("chevron_down", IconSize.XS)));

        var legend = new WrapPanel { Orientation = Avalonia.Layout.Orientation.Horizontal };
        var joinedName = Txt("", TextSize.Description);
        var joined = Row(LineMark(false), joinedName).With(r => (r.Margin, r.IsVisible) = (new Thickness(0, 0, Space.L, 0), false));
        chart.Joined = model => (joinedName.Text, joined.IsVisible) = (model, model != null);
        legend.Children.Add(Row(ZoneMark(), Txt("Most attractive quadrant", TextSize.Description, false, Muted)).With(r => r.Margin = new Thickness(0, 0, Space.L, 0)));
        legend.Children.Add(joined);
        legend.Children.Add(Row(LineMark(true), Txt("Pareto line", TextSize.Description, false, Muted)).With(r => r.Margin = new Thickness(0, 0, Space.L, 0)));
        // Every maker outside the catalog shares one color, so they are one "Other" entry, not a name each
        bool Named(string p) => Slot(p) <= Math.Min(all.Count, ChartSlots);
        foreach (var (p, name) in order.Where(Named).Select(p => (p, Providers.Name(p))).Concat(order.Where(p => !Named(p)).Take(1).Select(p => (p, "Other"))))
        {
            legend.Children.Add(Row(Dot(ChartKey(Slot(p))), Txt(name, TextSize.Description, false, Muted)).With(r => r.Margin = new Thickness(0, 0, Space.L, 0)));
        }

        if (map.Points.Any(p => p.Used))
        {
            legend.Children.Add(Row(UsedRing(), Txt($"in your logs, last {UsedDays} days", TextSize.Description, false, Muted)));
        }

        DockPanel.SetDock(picker, Dock.Right);
        var head = new DockPanel
        {
            Children =
            {
                picker,
                Txt("Artificial Analysis Intelligence Index · weighted cost in USD per task. Click a dot to join a model's effort levels.", TextSize.Description, false, Muted)
            }
        };
        var data = Btn("Data: Artificial Analysis", () => BenchmarksSection.Open(x, BenchmarkUpdate.Site), false, "open");
        data.HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Left;
        return new StackPanel { Spacing = Space.L, Children = { head, legend, chart, ValueTables(map, chart, Slot), data } };
    }

    private static Control ZoneMark() => new Border
    {
        Width = Sizes.Dot + Space.S,
        Height = Sizes.Dot + Space.S,
        Margin = new Thickness(0, 0, Space.S, 0),
        Opacity = 0.35
    }.Themed(Border.BackgroundProperty, SuccessMark);

    /// <summary>A piece of a line as the chart draws it, same color and thickness: the dotted Pareto line, or the solid one that joins effort levels.</summary>
    private static Control LineMark(bool dotted) => new Avalonia.Controls.Shapes.Line
    {
        StartPoint = new Point(Stroke.Medium, Stroke.Medium),
        EndPoint = new Point(Space.XXXL + Space.S, Stroke.Medium),
        StrokeThickness = Stroke.Medium,
        StrokeLineCap = Avalonia.Media.PenLineCap.Round,
        StrokeDashArray = dotted ? [ValueChart.Dash, ValueChart.Gap] : null,
        Margin = new Thickness(0, 0, Space.S, 0),
        VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center
    }.Themed(Avalonia.Controls.Shapes.Shape.StrokeProperty, Text);

    private static Control UsedRing() => new Border
    {
        Width = Sizes.Dot + Space.S,
        Height = Sizes.Dot + Space.S,
        CornerRadius = new CornerRadius(Radius.Pill),
        BorderThickness = new Thickness(Stroke.Medium),
        Margin = new Thickness(0, 0, Space.S, 0)
    }.Themed(Border.BorderBrushProperty, Text);

}
