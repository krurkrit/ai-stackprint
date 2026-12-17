// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Runtime.CompilerServices;

using AiStackprint.Models;
using AiStackprint.Services;

using Avalonia;
using Avalonia.Controls;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>
/// The number cells of the Dashboard's Usage card, from the logs of every app: tokens and estimated cost for today, the last 7 and 30 days, then the
/// top model, top app and busiest day of the last 30. They lead the grid and stand in for the apps it does not have, so it shows six cells.
/// </summary>
internal static partial class LimitsView
{
    private static readonly string[] _labels = ["Today", "Last 7 days", "Last 30 days", "Top model, 30 days", "Top app, 30 days", "Busiest day, 30 days"];
    private static readonly int[] _days = [1, 7, 30, 30, 30, 30];   // how far back each one reads

    // The last count of each window's state, shown at once while the logs are read again
    private static readonly ConditionalWeakTable<AppState, PeriodUse> _last = [];

    private sealed record PeriodUse(DateTime Day, IReadOnlyList<Figure> Figures);

    /// <summary>A number or name with what it is under it, and for a period its estimated cost.</summary>
    private sealed record Figure(string Value, string Caption, string? Cost = null);

    /// <summary>Six cells less one per app; past five apps, what the last row leaves free.</summary>
    private static List<Border> NumberCells(Ctx x, int apps)
    {
        var count = apps < _labels.Length ? _labels.Length - apps : 3 - apps % 3;
        var hosts = Enumerable.Range(0, count).Select(_ => new ContentControl()).ToList();
        var defs = x.S.Defs.Where(d => x.ShownApps.Any(a => a.Id == d.Id)).ToList();
        var projects = x.S.Projects.ToList();
        var day = DateTime.Today;
        PeriodUse Count(CancellationToken ct)
        {
            // One read, of the longest period shown
            var read = UsageReport.Compute(defs, projects, day.AddDays(1 - _days[count - 1]), ct, x.Archive);
            var use = new PeriodUse(day, [.. Enumerable.Range(0, count).Select(i => FigureOf(i, read, DateOnly.FromDateTime(day)))]);
            _last.AddOrUpdate(x.S, use);
            return use;
        }

        void Show(PeriodUse use, bool busy)
        {
            for (var i = 0; i < count; i++)
            {
                hosts[i].Content = Numbers(use.Figures[i], busy && i == 0);   // one spinner is enough
            }
        }

        if (_last.TryGetValue(x.S, out var last) && last.Day == day && last.Figures.Count >= count)
        {
            Show(last, busy: true);
            Fire.Forget(Again());
        }
        else
        {
            // The first cell says what is going on; the others fill when the same read is done
            Busy.Into(hosts[0], "Reading logs…", Count, use =>
            {
                Show(use, busy: false);
                return (Control)hosts[0].Content!;
            });
        }

        return [.. hosts.Select((host, i) => new Border
        {
            CornerRadius = new CornerRadius(Radius.M),
            Padding = new Thickness(Space.L),
            VerticalAlignment = Avalonia.Layout.VerticalAlignment.Top,
            Child = new StackPanel { Spacing = Space.M, Children = { Txt(_labels[i], TextSize.Small, true), host } }
        }.Themed(Border.BackgroundProperty, Subtle))];

        async Task Again()
        {
            try
            {
                var use = await Task.Run(() => Count(default));
                Show(use, busy: false);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or System.Text.Json.JsonException)
            {
                Show(last, busy: false);   // the last count stays
            }
        }
    }

    private static Figure FigureOf(int cell, List<AppUsage> read, DateOnly today)
    {
        var first = today.AddDays(1 - _days[cell]);
        var buckets = read.SelectMany(a => a.Result.Buckets).Where(b => b.Day >= first).ToList();
        var total = buckets.Sum(Tokens);
        if (cell < 3)
        {
            return new Figure(UsageCard.Fmt(total), "tokens", AppUsage.CostOf(buckets) is { } cost ? UsageCard.Money(cost) : null);
        }

        if (total == 0)
        {
            return new Figure("–", "no use yet");
        }

        if (cell == 5)
        {
            var best = buckets.GroupBy(b => b.Day).MaxBy(g => g.Sum(Tokens))!;
            return new Figure(best.Key.ToString("d MMM"), $"{UsageCard.Fmt(best.Sum(Tokens))} tokens");
        }

        var (name, tokens) = (cell == 3
            ? buckets.GroupBy(b => b.Model).Select(g => (g.Key, g.Sum(Tokens)))
            : read.Select(a => (a.App.Name, a.Result.Buckets.Where(b => b.Day >= first).Sum(Tokens)))).MaxBy(t => t.Item2);
        return new Figure(name, $"{(double)tokens / total:P0} of tokens");

        static long Tokens(UsageBucket b) => b.Input + b.Output + b.CacheWrite;
    }

    private static StackPanel Numbers(Figure f, bool busy)
    {
        var value = Quiet(Title(f.Value, TextSize.Page).With(t => t.TextTrimming = Avalonia.Media.TextTrimming.CharacterEllipsis), f.Value);
        ToolTip.SetTip(value, f.Value);   // a long model name is cut
        var sp = new StackPanel { Spacing = Space.XS, Children = { value, Txt(f.Caption, TextSize.Caption, false, Muted) } };
        if (f.Cost != null)
        {
            sp.Children.Add(Title(f.Cost, TextSize.Page).With(t => t.Margin = new Thickness(0, Space.M, 0, 0)));
            sp.Children.Add(Txt("estimated cost", TextSize.Caption, false, Muted));
        }

        if (busy)
        {
            sp.Children.Add(Busy.Inline(true, "Reading logs…"));
        }

        return sp;
    }
}
