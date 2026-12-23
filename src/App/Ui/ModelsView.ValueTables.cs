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
                Txt("Best value", TextSize.Body, true),
                Txt("On the Pareto line: nothing as cheap scores higher.", TextSize.Description, false, Muted),
                RunTable(map.Front.OrderByDescending(p => p.Score), chart, slot, "Nothing on the line."),
                Txt("Models you used", TextSize.Body, true).With(t => t.Margin = new Avalonia.Thickness(0, Space.L, 0, 0)),
                RunTable(mine, chart, slot, $"No scored model in your logs of the last {UsedDays} days.")
            }
        };
    }

    /// <remarks>A click opens a catalog model in the Catalog; any other model is shown on the chart.</remarks>
    private Control RunTable(IEnumerable<ValuePoint> runs, ValueChart chart, Func<string, int> slot, string empty)
    {
        Col[] cols = [new("Model", "3*"), new("Effort", "*"), new("Provider", "*"), new("Cost per task", "*", true), new("Score", "*", true)];
        return Table.Build(cols, runs.Select(p => new TableRow(
            [
                Row(Dot(ChartKey(slot(p.Provider))), Txt(p.Model, TextSize.TableCell, true)),
                Txt(p.Effort.ToLowerInvariant(), TextSize.TableCell),
                Txt(Providers.Name(p.Provider), TextSize.TableCell),
                Txt(ValueChart.Money(p.Cost), TextSize.TableCell),
                Txt(p.Score.ToString("0", CultureInfo.InvariantCulture), TextSize.TableCell)
            ],
            p.Key is { } key ? () => OpenInCatalog(key) : () => chart.Show(p.Model))), empty);
    }
}
