// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

using Avalonia.Controls;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>The chart of the Hooks page's Usage tab: how often hooks ran (worked, failed) or how long they took (by event), and the time columns of its list.</summary>
internal partial class HooksView
{
    private const string RunsView = "runs", TimeView = "time";

    private Control Chart()
    {
        if (x.S.Hooks.TrueForAll(h => !UseOf(h).Runs.Known))
        {
            return UseCard.Unknown(x);
        }

        var from = UseCells.From(x);
        var today = UseCells.Today;
        if (x.S.State.HookTime)
        {
            return TimeChart(from, today);
        }

        long[] Days(string kind) => new UseHistory(from, [.. _runs.Where(u => u.Kind == kind)], false).PerDay(from, today);
        long[] all = Days(ItemUse.Hook), failed = Days(ItemUse.HookFailed);
        return UseCard.Framed(x, UseCard.Body(x, ShowUses,
            [
                (T.Get("uses.timesRun"), all.Sum().ToString("N0")), (T.Get("uses.failed"), failed.Sum().ToString("N0")),
                (T.Get("uses.failsAlways"), x.S.Hooks.Count(h => UseOf(h).FailsEveryTime(from)).ToString("N0")), (T.Get("uses.notKnown"), x.S.Hooks.Count(h => !UseOf(h).KnownFrom(from)).ToString("N0"))
            ],
            [new(T.Get("uses.worked"), [.. all.Zip(failed, (a, f) => a - f)], ChartKey(1)), new(T.Get("uses.failed"), failed, ErrorMark)], x.Uses.Kept(null), today, false, View()));
    }

    /// <summary>Every run with a time, a color per event: also the runs whose hook the log does not name.</summary>
    private Border TimeChart(DateOnly from, DateOnly today)
    {
        var runs = _runs.Where(u => u.Kind == ItemUse.Hook && u.Day >= from).ToList();
        var labels = x.S.Hooks.DistinctBy(h => h.Event, StringComparer.OrdinalIgnoreCase).ToDictionary(h => h.Event, h => h.EventLabel, StringComparer.OrdinalIgnoreCase);
        var series = runs.GroupBy(u => u.HookParts.Event, StringComparer.OrdinalIgnoreCase)
            .Select(g => new UseCard.Series(labels.GetValueOrDefault(g.Key, g.Key), new UseHistory(from, [.. g], false).MsPerDay(from, today))).ToList();
        var time = UseTime.Sum(runs.Select(u => u.Time));
        string Value(Func<UseTime, long> of) => time == null ? "–" : UseTimes.Text(of(time));
        return (Border)UseCard.Framed(x, UseCard.Body(x, ShowUses,
            [
                (T.Get("uses.totalTime"), Value(t => t.Ms)), (T.Get("uses.averageTime"), Value(t => t.Average)),
                (T.Get("uses.slowest"), Value(t => t.Slowest)), (T.Get("uses.perDay"), Value(t => t.Ms / x.S.State.UseDays))
            ],
            series, x.Uses.Kept(null), today, false, View(), true), TimeHelp());
    }

    /// <summary>Runs or Time: the choice is remembered.</summary>
    private Control View() => Segmented([(T.Get("uses.view.runs"), RunsView), (T.Get("uses.totalTime.short"), TimeView)], x.S.State.HookTime ? TimeView : RunsView, v =>
    {
        x.S.State.HookTime = v == TimeView;
        StateStore.Save(x.S.State);
        ShowUses();
    });

    private static Button TimeHelp()
    {
        var b = IconBtn("info", T.Get("uses.time.help"), () => { });
        b.Flyout = InfoFlyout.Make(HeaderHelp.Panel(T.Get("uses.time.help"),
        [
            (T.Get("uses.totalTime"), T.Get("uses.time.help.total")), (T.Get("uses.time.help.missing"), T.Get("uses.time.help.missing.text"))
        ]), PlacementMode.BottomEdgeAlignedRight);
        return b;
    }

    /// <summary>What the chart is about comes first: the most time, or the most failures and then runs.</summary>
    private IEnumerable<Hook> InOrder(List<Hook> shown, DateOnly from) => x.S.State.HookTime
        ? shown.OrderByDescending(h => UseOf(h).Runs.Time(from)?.Ms ?? -1).ThenByDescending(h => UseOf(h).KnownFrom(from))
        : shown.OrderByDescending(h => UseOf(h).Failed.Count(from)).ThenByDescending(h => UseOf(h).Runs.Count(from));

    /// <param name="sum">A sum has only the runs counted, so it is "at least" where the log does not name some.</param>
    private static Control Took(bool known, HookUse use, DateOnly from, Func<UseTime, long> of, bool sum) =>
        !known || use.Runs.Time(from) is not { } time ? UseCells.None()
        : Txt(UseTimes.Text(of(time)), TextSize.TableCell).With(t => ToolTip.SetTip(t, sum && use.AtLeast(from) ? T.Get("uses.unnamed.tip") : null));
}
