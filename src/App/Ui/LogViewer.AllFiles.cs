// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using AiStackprint.Services;

using Avalonia.Controls;
using Avalonia.Controls.Primitives;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>Search across the app's log files (newest first): the results are grouped by file, and a click opens that file in Raw at the line.</summary>
internal partial class LogViewer
{
    private const int MaxFiles = 200, MaxHitsPerFile = 20;
    private readonly ToggleButton _all = new()
    {
        Content = T.Get("viewer.allFiles"),
        IsChecked = true,
        Padding = new Avalonia.Thickness(Space.M, Space.XS)
    };
    private SearchHit? _pending;   // a line to go to once the file that was opened for a search result has loaded

    /// <summary>The app's log files, newest first (the Files list).</summary>
    public Func<List<LogFile>>? Files { get; set; }

    /// <summary>Opens another file in the viewer.</summary>
    public Action<LogFile>? OpenFile { get; set; }

    private bool Several => Files?.Invoke().Count > 1;
    private bool AllFiles => _all.IsChecked == true && Several;

    private async Task SearchAllAsync()
    {
        LogQuery? p;
        try { p = LogQuery.Parse(_query.Text, _case.IsChecked == true, _regex.IsChecked == true, steps: false); }
        catch (ArgumentException) { p = null; }
        if (p == null)
        {
            _results.Content = _regex.IsChecked == true ? Panel(Txt(T.Get("viewer.invalidPattern"), TextSize.Description, false, Muted)) : null;
            return;
        }
#pragma warning disable S2930 // disposed in the finally below when done or replaced
        var cts = _search = new CancellationTokenSource();
#pragma warning restore S2930
        var files = Files!().Where(f => !f.Path.EndsWith(".db", StringComparison.OrdinalIgnoreCase)).Take(MaxFiles).ToList();
        _results.Content = Panel(Busy.Loading(T.Get("viewer.searchingFiles"), 14));
        try
        {
            var found = await Task.Run(() => FindIn(files, p, cts.Token), cts.Token);
            if (cts.IsCancellationRequested)
            {
                return;
            }

            var rows = new List<Func<Control>>();
            var index = 0;
            var names = new SessionNames();
            foreach (var (f, hits) in found)
            {
                var called = names.Of(f.Path);
                var head = $"{(called == null ? "" : called + " · ")}{T.Date(f.Modified, "date.sortable")} · {f.Label} · {hits.Count}{(hits.Count >= MaxHitsPerFile ? "+" : "")}";
                rows.Add(() => Txt(head, TextSize.Badge, true, Muted).With(t => t.Margin = new Avalonia.Thickness(Space.XS, Space.M, 0, Space.XXS)));
                foreach (var h in hits)
                {
                    var file = f;
                    var hit = h;
                    _jumps.Add(() => GoTo(file, hit));
                    var at = index++;
                    rows.Add(() => Hit((h.Source != null ? T.Get("viewer.subAgent") + " · " : "") + T.Get("viewer.line", ("number", h.Line)), h.Text, p, at));
                }
            }

            var total = found.Sum(g => g.Hits.Count);
            _results.Content = Panel(Count(total == 0 ? T.Get("viewer.noMatches") : T.Get("viewer.matchesIn", ("matches", T.Get("viewer.matches", ("count", total))), ("files", T.Get("common.files", ("count", found.Count))))), rows);
        }
        catch (OperationCanceledException) { }
        finally
        {
            if (_search == cts)
            {
                _search = null;
            }

            cts.Dispose();
        }
    }

    private static List<(LogFile File, List<SearchHit> Hits)> FindIn(List<LogFile> files, LogQuery p, CancellationToken ct)
    {
        var found = new List<(LogFile, List<SearchHit>)>();
        var total = 0;
        foreach (var f in files)
        {
            ct.ThrowIfCancellationRequested();
            try
            {
                var hits = LogSearch.File(f.Path, p, Math.Min(MaxHitsPerFile, LogSearch.MaxHits - total), ct);
                if (f.Format == "claude-session")
                {
                    foreach (var agent in SessionAgents.AgentFiles(f.Path))   // the sub-agents' own files: their lines are reached by their file and line
                    {
                        ct.ThrowIfCancellationRequested();
                        if (hits.Count >= MaxHitsPerFile)
                        {
                            break;
                        }

                        hits.AddRange(LogSearch.File(agent, p, MaxHitsPerFile - hits.Count, ct).Select(h => h with { Source = agent }));
                    }
                }

                if (hits.Count > 0)
                {
                    found.Add((f, hits));
                    total += hits.Count;
                }
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }   // a file in use or unreadable: left out
            if (total >= LogSearch.MaxHits)
            {
                break;
            }
        }

        return found;
    }

    /// <summary>A result in some file: it goes to that line in the view you are in (the step that holds it in Conversation and Compact, the row in Lines, the line in Raw).</summary>
    private void GoTo(LogFile f, SearchHit h)
    {
        _pending = h;
        if (f.Path != _file?.Path)
        {
            OpenFile?.Invoke(f);   // GoToPending goes to the line once it has loaded
        }
        else
        {
            GoToPending();
        }
    }

    /// <summary>After a file has loaded (or at once for the open file): goes to the line a search result pointed at.</summary>
    private void GoToPending()
    {
        if (_pending is not { } h)
        {
            return;
        }

        if (h.Source != null && !ShowReadable)
        {
            _pending = null;
            _status.Text = T.Get("viewer.subAgentSteps");
            return;
        }

        if (ShowReadable)
        {
            var covered = _readable?.Index.Covers(h.Source, h.Line) == true;   // some shown step starts at or before the result
            var shown = covered && (h.Source != null || (_linesOk && h.Line <= _lastLine));   // the lines are the file's (not those of a file shown cut to its end), and the part shown reaches the result
            if (!shown && h.Source == null && _aroundLine != h.Line)
            {
                ShowLine(h.Line);   // a result the steps shown do not hold: the steps around it are read from the file; this runs again when they are shown
                return;
            }

            if (!shown && h.Source != null && !string.Equals(_aroundAgent, h.Source, StringComparison.OrdinalIgnoreCase))
            {
                ShowAgent(h.Source);   // an agent that is not in the part shown: the part of the session around it is read; this runs again when it is shown
                return;
            }

            _pending = null;
            if (!shown && h.Source != null)
            {
                _status.Text = T.Get("viewer.subAgentNotShown");
                return;
            }

            RevealAt(h.Source, h.Line, FadeSeconds);
        }
        else if (_code != null)
        {
            _pending = null;
            Jump(h);
        }
    }
}
