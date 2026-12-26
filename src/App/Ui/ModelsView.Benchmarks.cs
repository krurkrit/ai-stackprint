// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Globalization;

using AiStackprint.Services;

using Avalonia.Controls;
using Avalonia.Threading;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>The Benchmarks radar of the Models page: the models in the slots on Artificial Analysis scores, speed and cost (<see cref="BenchmarkCompare"/>).</summary>
internal partial class ModelsView
{
    /// <summary>The second radar card, under the first; a hint with a button when benchmarks are off or not downloaded yet.</summary>
    private Control BenchmarkCard(List<ModelRow> models)
    {
        if (!BenchmarksSection.Ready(x))
        {
            return Section("data_pie", T.Get("models.benchmarks"), Hint(T.Get("models.benchmarks.needsKey"),
                Btn(T.Get("models.benchmarks.settings"), () => x.Go("Settings:Benchmarks"), false, "settings")));
        }

        var rows = BenchmarkStore.Load();
        if (rows.Count == 0)
        {
            var again = new ContentControl();
            return Section("data_pie", T.Get("models.benchmarks"), Hint(x.S.State.BenchmarkResult is { Length: > 0 } why ? T.Get("models.noScores") + " " + why : T.Get("models.noScores"),
                Btn(T.Get("models.downloadNow"), async () =>
                {
                    again.Content = Busy.Loading(T.Get("limits.asking", ("host", BenchmarkUpdate.Host)));
                    await BenchmarksSection.Fetch(x);
                    x.Refresh();
                }, true, "arrow_sync"), again));
        }

        var r = BenchmarkCompare.Score([.. models.Select(m => m.Key)], [.. _rows.Select(m => m.Key)], rows);
        if (r.Scores.Count == 0)
        {
            return Section("data_pie", T.Get("models.benchmarks"), Hint(T.Get("models.noScoresFor", ("models", string.Join(", ", r.Missing))), null));
        }

        var legend = new StackPanel
        {
            Spacing = Space.M,
            VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center,
            MinWidth = Widths.LabelL
        };
        foreach (var (s, i) in r.Scores.Select((s, i) => (s, i)))
        {
            var color = ChartKey(_picked.IndexOf(s.Key) + 1);
            var dot = new Border
            {
                Width = Sizes.Dot,
                Height = Sizes.Dot,
                CornerRadius = new Avalonia.CornerRadius(Radius.Pill)
            }.Themed(Border.BackgroundProperty, color);
            legend.Children.Add(Row(dot, Txt(s.Key, TextSize.Body, true), Txt(r.Variants[i], TextSize.Description, false, Muted)));
        }

        if (r.Missing.Count > 0)
        {
            legend.Children.Add(Txt(T.Get("models.noScoresForSome", ("models", string.Join(", ", r.Missing))), TextSize.Description, false, Muted));
        }

        legend.Children.Add(Txt(T.Get("models.benchmarks.legend"),
            TextSize.Description, false, Muted).With(t => t.MaxWidth = Widths.LabelL * 1.5));
        legend.Children.Add(Btn(T.Get("models.benchmarks.data"), () => BenchmarksSection.Open(x, BenchmarkUpdate.Site), false, "open"));
        var body = new StackPanel
        {
            Orientation = Avalonia.Layout.Orientation.Horizontal,
            Spacing = Space.XXL,
            Children = { RadarChart.Build(BenchmarkCompare.Axes, r.Scores, [.. r.Scores.Select(s => ChartKey(_picked.IndexOf(s.Key) + 1))], BenchmarkText), legend }
        };
        return Section("data_pie", T.Get("models.benchmarks"), body);
    }

    private static Control Hint(string text, Control? button, Control? extra = null)
    {
        var sp = new StackPanel
        {
            Spacing = Space.L,
            Children = { Txt(text, TextSize.Description, false, Muted) }
        };
        if (button != null)
        {
            sp.Children.Add(Row(button, extra ?? new Control()));
        }

        return sp;
    }

    /// <summary>Downloads the benchmarks in the background when they are due (turned on, a key, a day since the last): the page shows them when it is redrawn.</summary>
    private void RefreshBenchmarksWhenDue()
    {
        if (BenchmarksSection.Due(x))
        {
            Dispatcher.UIThread.Post(async () =>
            {
                await BenchmarksSection.Fetch(x);
                x.Refresh();
            });
        }
    }

    private static string BenchmarkText(int axis, double? v)
    {
        if (v == null)
        {
            return T.Get("models.unknown");
        }

        var n = v.Value;
        return BenchmarkCompare.Axes[axis].Field switch
        {
            "speed" => T.Get("models.tokensPerSecond", ("number", n.ToString("0.#", CultureInfo.InvariantCulture))),
            "firstToken" => T.Get("models.seconds", ("number", n.ToString("0.##", CultureInfo.InvariantCulture))),
            "costPerTask" => T.Get("models.perTask", ("cost", "$" + n.ToString("0.00##", CultureInfo.InvariantCulture))),
            _ => n.ToString("0.#", CultureInfo.InvariantCulture)
        };
    }
}
