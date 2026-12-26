// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using AiStackprint.Services;

using Avalonia;
using Avalonia.Controls;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>Summary of one app's logs for 7 days / 30 days / all. Session totals are computed in the background.</summary>
internal class LogSummaryCard
{
    private readonly ContentControl _body = new();
    /// <summary>Range shown: 7, 30 or 0 (all). Kept when the Logs page replaces the card.</summary>
    public int Days { get; set; } = 30;   // like Usage and "Every session"
    private CancellationTokenSource? _cts;
    private IReadOnlyList<LogFile> _files = [];

    public Control Build(IReadOnlyList<LogFile> files)
    {
        _files = files;
        var range = new ContentControl();
        void Switch() => range.Content = W.Segmented([(T.Get("common.all"), "0"), (T.Get("common.days", ("count", 30)), "30"), (T.Get("common.days", ("count", 7)), "7")], Days.ToString(), v =>   // biggest first, like every period switch
        {
            Days = int.Parse(v);
            Switch();
            Refresh();
        });
        Switch();
        Refresh();
        return Section("data_pie", T.Get("logSummary.title"), _body.Free(), range);
    }

    /// <summary>Leaving the page: stop any calculation and drop the shown result.</summary>
    public void Release()
    {
        _cts?.Cancel();
        _cts = null;
        _body.Content = null;
        _files = [];
        _result = false;
    }

    private bool _result;   // a result is on screen

    /// <summary>Recomputes, e.g. after the watcher saw new files.</summary>
    public void Update(IReadOnlyList<LogFile> files)
    {
        _files = files;
        Refresh();
    }

    private void Refresh() => Fire.Forget(RefreshAsync());

    private async Task RefreshAsync()
    {
        _cts?.Cancel();
#pragma warning disable S2930 // disposed in the finally below when done or replaced
        var cts = _cts = new CancellationTokenSource();
#pragma warning restore S2930
        _body.Content ??= Busy.Loading(T.Get("logSummary.calculating"));   // a refresh keeps the last result on screen

        var files = _files;
        var since = Days == 0 ? (DateTime?)null : DateTime.Today.AddDays(1 - Days);
        try
        {
            var s = await Task.Run(() => LogSummary.Compute(files, since, cts.Token), cts.Token);
            if (!cts.IsCancellationRequested)
            {
                var shown = Show(s, files.Any(f => LogParsers.Find(f.Format) == null));
                _body.Content = _result ? shown : Reveal.Fade(shown);   // the first result fades in over the loading icon; later ones replace it in place
                _result = true;
            }
        }
        catch (OperationCanceledException) { }
        finally
        {
            if (_cts == cts)
            {
                _cts = null;
            }

            cts.Dispose();   // finished or replaced: a newer refresh has its own
        }
    }

    private static StackPanel Show(LogStats s, bool hasTextLogs)
    {
        var w = new WrapPanel();
        void Add(string t, string? key = null) => w.Children.Add(Chip(t, key).With(c => c.Margin = new Thickness(0, 0, Space.M, Space.M)));
        Add(T.Get("logSummary.files", ("files", T.Get("common.files", ("count", s.Files))), ("size", LogViewer.Size(s.Bytes))));
        if (s.Newest is { } n)
        {
            Add(T.Get("logSummary.lastActivity", ("date", T.Date(n, "date.sortable"))));
        }

        if (s.Oldest is { } o && s.Files > 1)
        {
            Add(T.Get("logSummary.oldest", ("date", o.ToString("yyyy-MM-dd"))));
        }

        if (s.Errors + s.Warnings > 0 || hasTextLogs)   // zeros only where there is a text log to count
        {
            Add(T.Get("logSummary.errorLines", ("count", s.Errors)), s.Errors > 0 ? ErrorMark : null);
            Add(T.Get("logSummary.warningLines", ("count", s.Warnings)), s.Warnings > 0 ? WarningMark : null);
        }
        if (s.TextCapped)
        {
            Add(T.Get("logSummary.capped"));
        }

        if (s.Sessions > 0)
        {
            Add(T.Get("common.sessions", ("count", s.Sessions)));
            Add(T.Get("logSummary.prompts", ("count", s.Prompts)));
            Add(T.Get("logSummary.toolCalls", ("count", s.ToolCalls)));
            if (s.SubAgentSteps > 0)
            {
                Add(T.Get("logSummary.subAgentSteps", ("count", s.SubAgentSteps)));
            }

            if (s.InputTokens + s.OutputTokens > 0)
            {
                Add(T.Get("logSummary.tokens", ("in", s.InputTokens), ("out", s.OutputTokens)));
            }

            if (s.Models.Count > 0)
            {
                Add(string.Join(", ", s.Models));
            }
        }
        var sp = new StackPanel
        {
            Spacing = Space.S,
            Children = { w }
        };
        if (s.TopTools.Count > 0)
        {
            sp.Children.Add(Txt(T.Get("logSummary.topTools", ("tools", string.Join(" · ", s.TopTools.Select(t => $"{t.Tool} {t.Count:N0}")))), TextSize.Description, false, Muted));
        }

        if (s.Largest.Count > 0)
        {
            sp.Children.Add(Txt(T.Get("logSummary.largest", ("files", string.Join(" · ", s.Largest.Select(f => $"{Path.GetFileName(f.Path)} {LogViewer.Size(f.Size)}")))), TextSize.Description, false, Muted));
        }

        if (s.Files == 0)
        {
            sp.Children.Add(Txt(T.Get("logSummary.none"), TextSize.Description, false, Muted));
        }

        return sp;
    }
}
