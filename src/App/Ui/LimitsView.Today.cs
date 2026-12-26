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
    private static readonly int[] _days = [1, 7, 30, 30, 30, 30];   // how far back each cell reads

    private static string Label(int cell) => cell switch
    {
        0 => T.Get("date.today"),
        1 => T.Get("numbers.last7"),
        2 => T.Get("numbers.last30"),
        3 => T.Get("numbers.model"),
        4 => T.Get("numbers.app"),
        _ => T.Get("numbers.day")
    };

    // The last count of each window's state, shown at once while the logs are read again
    private static readonly ConditionalWeakTable<AppState, PeriodUse> _last = [];

    private sealed record PeriodUse(DateTime Day, IReadOnlyList<Figure> Figures, bool Any);

    /// <summary>A number or name with what it is under it, and for a period its estimated cost.</summary>
    private sealed record Figure(string Value, string Caption, string? Cost = null);

    /// <summary>
    /// Six cells less one per app; past five apps, what the last row leaves free. With no use in the last 30 days the list turns into one line across
    /// the card that says what would fill it, and <paramref name="changed"/> asks for the card to be laid out again.
    /// </summary>
    private static List<Control> NumberCells(Ctx x, int apps, Action changed)
    {
        var count = apps < _days.Length ? _days.Length - apps : 3 - apps % 3;
        var hosts = Enumerable.Range(0, count).Select(_ => new ContentControl()).ToList();
        var defs = x.ShownDefs;
        var projects = x.S.Projects.ToList();
        var day = DateTime.Today;
        var cells = new List<Control>();
        var note = Txt(T.Get("numbers.none"),
            TextSize.Description, false, Muted).With(t => t.TextWrapping = Avalonia.Media.TextWrapping.Wrap);
        var none = new StackPanel { Spacing = Space.M, Children = { note } };
        Grid.SetColumnSpan(none, 3);

        var tiles = hosts.Select((host, i) => (Control)new Border
        {
            CornerRadius = new CornerRadius(Radius.M),
            Padding = new Thickness(Space.L),
            VerticalAlignment = Avalonia.Layout.VerticalAlignment.Top,
            Child = new StackPanel { Spacing = Space.M, Children = { Txt(Label(i), TextSize.Badge, true), host } }
        }.Themed(Border.BackgroundProperty, Subtle)).ToList();
        PeriodUse Count(CancellationToken ct)
        {
            // One read, of 30 days: the longest period a cell shows, and what "no use" means
            var read = UsageReport.Compute(defs, projects, day.AddDays(1 - _days[^1]), ct, x.Archive);
            var today = DateOnly.FromDateTime(day);
            var any = read.SelectMany(a => a.Result.Buckets).Any(b => b.Day >= today.AddDays(1 - _days[^1]) && b.Input + b.Output + b.CacheWrite > 0);
            var use = new PeriodUse(day, [.. Enumerable.Range(0, count).Select(i => FigureOf(i, read, today))], any);
            _last.AddOrUpdate(x.S, use);
            return use;
        }

        void Show(PeriodUse use, bool busy)
        {
            if (use.Any == cells.Contains(none))
            {
                cells.Clear();
                cells.AddRange(use.Any ? tiles : [none]);
                changed();
            }

            none.Children.RemoveRange(1, none.Children.Count - 1);
            if (!use.Any && busy)
            {
                none.Children.Add(Busy.Inline(true, T.Get("usage.readingLogs")));   // the refresh spinner: the tiles that would show it are not on the card
            }

            for (var i = 0; i < count; i++)
            {
                hosts[i].Content = Numbers(use.Figures[i], busy && i == 0);   // one spinner is enough
            }
        }

        cells.AddRange(tiles);

        if (_last.TryGetValue(x.S, out var last) && last.Day == day && last.Figures.Count >= count)
        {
            Show(last, busy: true);
            Fire.Forget(Again());
        }
        else
        {
            // The first cell says what is going on; the others fill when the same read is done
            Busy.Into(hosts[0], T.Get("usage.readingLogs"), Count, use =>
            {
                Show(use, busy: false);
                return (Control)hosts[0].Content!;
            });
        }

        return cells;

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
            return new Figure(UsageCard.Fmt(total), T.Get("numbers.tokens"), AppUsage.CostOf(buckets) is { } cost ? UsageCard.Money(cost) : null);
        }

        if (total == 0)
        {
            return new Figure("–", T.Get("numbers.noUse"));
        }

        if (cell == 5)
        {
            var best = buckets.GroupBy(b => b.Day).MaxBy(g => g.Sum(Tokens))!;
            return new Figure(T.Date(best.Key.ToDateTime(TimeOnly.MinValue), "date.day"), T.Get("common.tokens", ("tokens", UsageCard.Fmt(best.Sum(Tokens)))));
        }

        var (name, tokens) = (cell == 3
            ? buckets.GroupBy(b => b.Model).Select(g => (g.Key, g.Sum(Tokens)))
            : read.Select(a => (a.App.Name, a.Result.Buckets.Where(b => b.Day >= first).Sum(Tokens)))).MaxBy(t => t.Item2);
        return new Figure(name, T.Get("numbers.share", ("percent", ((double)tokens / total).ToString("P0"))));

        static long Tokens(UsageBucket b) => b.Input + b.Output + b.CacheWrite;
    }

    private static StackPanel Numbers(Figure f, bool busy)
    {
        var value = Quiet(Figure(f.Value).With(t => t.TextTrimming = Avalonia.Media.TextTrimming.CharacterEllipsis), f.Value);
        ToolTip.SetTip(value, f.Value);   // a long model name is cut
        var sp = new StackPanel { Spacing = Space.XS, Children = { value, Txt(f.Caption, TextSize.Description, false, Muted) } };
        if (f.Cost != null)
        {
            sp.Children.Add(Figure(f.Cost).With(t => t.Margin = new Thickness(0, Space.M, 0, 0)));
            sp.Children.Add(Txt(T.Get("numbers.cost"), TextSize.Description, false, Muted));
        }

        if (busy)
        {
            sp.Children.Add(Busy.Inline(true, T.Get("usage.readingLogs")));
        }

        return sp;
    }
}
