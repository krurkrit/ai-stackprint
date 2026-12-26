// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>
/// "Effort": what the models used at each effort level (<see cref="Effort"/>), on the Usage page for all projects and on a project's Overview for that one:
/// tokens per day stacked by level and a table with cost per reply. The Model menu narrows it.
/// </summary>
internal static class EffortCard
{
    /// <summary>The card; null when no log in the period says a level (then there is nothing to compare).</summary>
    /// <param name="off">The models the menu leaves out; kept by the page.</param>
    public static Border? Build(string title, IReadOnlyList<UsageBucket> buckets, int days, HashSet<string> off)
    {
        if (!buckets.Any(b => b.Effort != null))
        {
            return null;
        }

        var models = buckets.GroupBy(b => b.Model).Select(g => (g.Key, g.Key, g.Sum(b => b.Messages))).OrderByDescending(m => m.Item3).ToList();
        KeepOffered(off, [.. models.Select(m => m.Item1)]);
        var body = new ContentControl();
        FilterMenu? menu = null;
        void Fill()
        {
            menu?.Update(models.Count);
            body.Content = Body([.. buckets.Where(b => !off.Contains(b.Model))], days);
        }

        if (models.Count > 1)
        {
            menu = new FilterMenu(T.Get("provider.model"), () => models, off, Fill);
        }

        Fill();
        return Section("top_speed", title, body, menu == null ? [] : [menu]);
    }

    private static StackPanel Body(List<UsageBucket> buckets, int days)
    {
        var use = Effort.Use(buckets);
        var legend = new WrapPanel { ItemSpacing = Space.XL, LineSpacing = Space.XS };
        legend.Children.AddRange(use.Select(u => DotText(ItemNames.Effort(u.Level), EffortKey(u.Level))));
        var total = use.Sum(u => u.Cost ?? 0);
        var rows = use.Select(u => new TableRow(
        [
            DotText(ItemNames.Effort(u.Level), EffortKey(u.Level)), Share(total > 0 && u.Cost is { } part ? (double)(part / total) : null), Txt(u.Replies.ToString("N0"), TextSize.TableCell),
            Txt(UsageCard.Fmt(u.Output), TextSize.TableCell), Txt(u.Cost is { } c ? UsageCard.Money(c) : "–", TextSize.TableCell), Txt(u.CostPerReply is { } per ? $"${per:0.000}" : "–", TextSize.TableCell)
        ]));
        return new StackPanel
        {
            Spacing = Space.L,
            Children =
            {
                legend, DayBars.Build(Bars(buckets, use, days), [.. use.Select(u => EffortKey(u.Level))]),
                Table.Build([new Col(T.Get("effort.effort"), "2*", Min: 110), new Col(T.Get("effort.share"), "3*"), new Col(T.Get("effort.replies"), "1*", true), new Col(T.Get("effort.output"), "1*", true), new Col(T.Get("projects.column.cost"), "1*", true), new Col(T.Get("effort.perReply"), "1*", true)], rows),
                Txt(T.Get("effort.note") + (use.Exists(u => u.Level == null) ? " " + T.Get("effort.note.notRecorded") : "") + " " + T.Get("effort.note.bars"), TextSize.Description, false, Muted)
            }
        };
    }

    private static List<(DateOnly Day, double[] Parts, string Tip)> Bars(List<UsageBucket> buckets, List<EffortUse> use, int days)
    {
        var byDay = buckets.ToLookup(b => b.Day);
        var today = DateOnly.FromDateTime(DateTime.Today);
        return [.. Enumerable.Range(0, days).Select(i => today.AddDays(1 - days + i)).Select(d =>
        {
            double[] parts = [.. use.Select(u => (double)ProjectUse.TokensOf(byDay[d].Where(b => b.Effort == u.Level)))];
            var lines = use.Select((u, i) => (u.Level, Tokens: parts[i])).Where(p => p.Tokens > 0).Select(p => $"{ItemNames.Effort(p.Level)} {UsageCard.Fmt((long)p.Tokens)}").ToList();
            return (d, parts, $"{d:yyyy-MM-dd}\n" + (lines.Count == 0 ? T.Get("usage.none") : string.Join("\n", lines)));
        })];
    }

    private static Control Share(double? part)
    {
        if (part is not { } p)
        {
            return Txt("–", TextSize.TableCell, false, Muted);
        }

        var share = Math.Clamp(p, 0, 1);
        var bar = new Grid { Height = Sizes.Bar, VerticalAlignment = VerticalAlignment.Center, ColumnDefinitions = [new(share, GridUnitType.Star), new(1 - share, GridUnitType.Star)] };
        var track = new Border { CornerRadius = new CornerRadius(Radius.Pill) }.Themed(Border.BackgroundProperty, Subtle);
        Grid.SetColumnSpan(track, 2);
        bar.Children.Add(track);
        bar.Children.Add(new Border { CornerRadius = new CornerRadius(Radius.Pill) }.Themed(Border.BackgroundProperty, Accent));
        var cell = new Grid { ColumnDefinitions = [new(GridLength.Star), new(Widths.WidgetPercent, GridUnitType.Pixel)], ColumnSpacing = Space.M };
        var text = Txt($"{p * 100:0}%", TextSize.TableCell);
        Grid.SetColumn(text, 1);
        cell.Children.Add(bar);
        cell.Children.Add(text);
        return cell;
    }

    /// <summary>A session's level: "Medium", or "Medium → Max" from its first to its last level when it changed (the tip has every step); "–" when the log does not say.</summary>
    public static Control Steps(IReadOnlyList<string>? steps)
    {
        if (steps is not { Count: > 0 })
        {
            return Txt("–", TextSize.TableCell, false, Muted);
        }

        if (steps.Count == 1)
        {
            return DotText(ItemNames.Effort(steps[0]), EffortKey(steps[0]));
        }

        var row = new WrapPanel { ItemSpacing = Space.XS, Children = { DotText(ItemNames.Effort(steps[0]), EffortKey(steps[0])), Txt("→", TextSize.Description, false, Muted), DotText(ItemNames.Effort(steps[^1]), EffortKey(steps[^1])) } };
        ToolTip.SetTip(row, T.Get("effort.changed", ("steps", StepsText(steps))));
        return row;
    }

    /// <summary>"Medium → High → Max"; the middle of a long row of changes is left out.</summary>
    public static string StepsText(IReadOnlyList<string> steps) =>
        string.Join(" → ", steps.Count <= 8 ? steps.Select(ItemNames.Effort) : [.. steps.Take(4).Select(ItemNames.Effort), "…", .. steps.TakeLast(3).Select(ItemNames.Effort)]);
}
