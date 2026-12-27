// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

using Avalonia.Controls;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>
/// The Usage tab of the Hooks page: how often each hook ran and failed. A hook is never called unused: its event may just not have happened. Where the log does not
/// say which of several hooks ran, a row says "at least", or Not known (<see cref="HookUse"/>); the chart has every run.
/// </summary>
internal partial class HooksView
{
    private const string UsePage = "Hooks";

    private ContentControl _useHost = new();
    private Dictionary<Hook, HookUse> _uses = [];
    private List<ItemUse> _runs = [];
    private Action? _show;

    private bool OnUsage => UseTabs.OnUsage(x, UsePage);

    private HookUse UseOf(Hook h) => _uses.GetValueOrDefault(h, HookUse.Unknown);

    private void LeaveUses()
    {
        x.Uses.Forget(_show);
        _show = null;
        _useHost = new();
    }

    /// <summary>What is under the tabs: on Usage the chart first, then the search with its menus, and the list.</summary>
    private void FillBody(StackPanel body)
    {
        if (OnUsage)
        {
            body.Children.Add(_useHost.Free());
        }

        body.Children.Add(Bar().Build(_box!));
        body.Children.Add(_table.Free());
        Fill();
        if (OnUsage)
        {
            _show = () =>
            {
                (_uses, _runs) = UseMatch.Hooks(x.S.Hooks, x.Uses.ByApp!);
                ShowUses();
            };
            x.Uses.Read(_useHost, _show);
        }
    }

    private void ShowUses()
    {
        if (!OnUsage)
        {
            return;   // List was opened meanwhile
        }

        var host = _useHost;
        Avalonia.Threading.Dispatcher.UIThread.Post(() => host.Content = Chart());   // after Busy has put its result in the same place
        Fill();
    }

    private void FillUses(List<Hook> shown)
    {
        var from = UseCells.From(x);
        var read = x.Uses.ByApp != null;
        var shared = UseCells.Shared(x.S.Hooks.Select(h => h.EventLabel + h.What));
        var rows = (_query == "" ? InOrder(shown, from) : shown).Select(h =>
        {
            var use = UseOf(h);
            var known = use.KnownFrom(from);
            return new TableRow(
            [
                Table.NameDesc(h.EventLabel, shared.Contains(h.EventLabel + h.What) ? UseCells.Place(x, h.Apps, h.Project, h.Level) : ""),
                (h.Type == "command" ? Mono(h.What) : Txt(h.What, TextSize.TableCell)).With(t =>
                {
                    t.MaxLines = 3;
                    t.TextTrimming = Avalonia.Media.TextTrimming.CharacterEllipsis;
                    ToolTip.SetTip(t, t.Text);
                }),
                LastRun(read, use, known),
                known ? UseCells.Trend(use.Runs, from) : new Panel(),
                !read ? new Panel() : known ? Txt(Runs(use, from), TextSize.TableCell) : UseCells.None(),
                !read ? new Panel() : known ? Failures(use, from) : UseCells.None(),
                Took(read && known, use, from, t => t.Average, false),
                Took(read && known, use, from, t => t.Ms, true),
                LastError(h, use)
            ]);
        });
        _table.Content = TableSurface(Table.Build(
            [
                Cols.Name(T.Get("hooks.column.event"), "1.2*"), new Col(T.Get("column.runs"), "3*", Min: Widths.ColType), UseCells.LastCol(T.Get("uses.lastRun")), UseCells.TrendCol() with { Width = "2*" },
                Cols.Fixed(T.Get("uses.timesRun"), Widths.ColApp, true), Cols.Count(T.Get("uses.failed")),
                Cols.Count(T.Get("uses.averageTime")), Cols.Count(T.Get("uses.totalTime")), Cols.Button()
            ], rows, x.S.Hooks.Count == 0 ? T.Get("hooks.empty") : T.Get("common.noMatch")));
    }

    private static string Runs(HookUse use, DateOnly from)
    {
        var n = use.Runs.Count(from).ToString("N0");
        return use.AtLeast(from) ? T.Get("uses.atLeast", ("number", n)) : n;
    }

    /// <summary>A hook that did not run is no warning: its event may just not have happened.</summary>
    private static Control LastRun(bool read, HookUse use, bool known) =>
        !read ? new Panel()
        : !known ? Txt(T.Get("uses.notKnown"), TextSize.TableCell, false, Muted).With(t => ToolTip.SetTip(t, T.Get(use.Runs.Known ? "uses.unnamed.tip" : "uses.unknown.tip")))
        : UseCells.Last(true, use.Runs, null).With(c => (c as TextBlock)!.Themed(TextBlock.ForegroundProperty, use.Runs.Last == null ? Muted : W.Text));

    private static TextBlock Failures(HookUse use, DateOnly from)
    {
        var (n, of) = (use.Failed.Count(from), use.Runs.Count(from));
        return n == 0 ? Txt("0", TextSize.TableCell) : Txt(T.Get("uses.failedOf", ("number", n.ToString("N0")), ("percent", Math.Max(1, 100 * n / of))), TextSize.TableCell, false, ErrorKey);
    }

    /// <summary>Shows how it failed the last time, while its log is there.</summary>
    private Control LastError(Hook h, HookUse use) =>
        use.Failed.Uses.Where(u => u.Session != "").MaxBy(u => (u.Day, u.Id)) is { } last
            ? Btn(T.Get("uses.lastError"), () => _ = Dialogs.HookError(x, h, last))
            : new Panel();
}
