// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Globalization;

using AiStackprint.Services;

using Avalonia.Controls;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>The two tables under the Value chart: the runs on the Pareto line and the models in your logs.</summary>
internal partial class ModelsView
{
    /// <summary>The Catalog tab filtered to the model. Not through the window's navigation: that ignores the model sent last, so a second click would do nothing.</summary>
    private void OpenInCatalog(string key)
    {
        _selected = key;
        _query = key;
        _bar?.Clear();
        _box?.Text = key;

        Fill();
        _tabs!.SelectedIndex = 0;
    }

    private StackPanel ValueTables(ValueMap map, ValueChart chart, Func<string, int> slot)
    {
        var mine = map.Points.Where(p => p.Used).GroupBy(p => p.Key).Select(g => g.MaxBy(p => p.Score)!).OrderByDescending(p => p.Score).ToList();
        return new StackPanel
        {
            Spacing = Space.M,
            Children =
            {
                Txt(T.Get("models.value.best"), TextSize.Body, true),
                Txt(T.Get("models.value.best.note"), TextSize.Description, false, Muted),
                RunTable(map.Front.OrderByDescending(p => p.Score), chart, slot, T.Get("models.value.best.none")),
                Txt(T.Get("models.value.used"), TextSize.Body, true).With(t => t.Margin = new Avalonia.Thickness(0, Space.L, 0, 0)),
                RunTable(mine, chart, slot, T.Get("models.value.noneUsed", ("count", UsedDays)))
            }
        };
    }

    /// <remarks>A click opens a catalog model in the Catalog; any other model is shown on the chart.</remarks>
    private Control RunTable(IEnumerable<ValuePoint> runs, ValueChart chart, Func<string, int> slot, string empty)
    {
        Col[] cols = [new(T.Get("usage.model"), "3*"), new(T.Get("effort.effort"), "*"), new(T.Get("filter.provider"), "*"), new(T.Get("models.costPerTask"), "*", true), new(T.Get("models.score"), "*", true)];
        return Table.Build(cols, runs.Select(p => new TableRow(
            [
                Row(Dot(ChartKey(slot(p.Provider))), Txt(p.Model, TextSize.TableCell, true)),
                Txt(p.Effort.ToLowerInvariant(), TextSize.TableCell),
                Txt(ModelNames.Provider(p.Provider), TextSize.TableCell),
                Txt(ValueChart.Money(p.Cost), TextSize.TableCell),
                Txt(p.Score.ToString("0", CultureInfo.InvariantCulture), TextSize.TableCell)
            ],
            p.Key is { } key ? () => OpenInCatalog(key) : () => chart.Show(p.Model))), empty);
    }
}
