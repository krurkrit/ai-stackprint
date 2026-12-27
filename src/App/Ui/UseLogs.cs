// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using AiStackprint.Services;

using Avalonia.Controls;

namespace AiStackprint.Ui;

/// <summary>
/// What the session logs say was used, for every page with a Usage tab: read once per scan, off the UI thread, and only once such a tab is opened.
/// </summary>
internal sealed class UseLogs(Ctx x)
{
    private object? _of;                       // the scan the logs were read for
    private Action? _show;                     // draws the page that shows now (another may have asked for the read)

    /// <summary>By app and account; null until the first read is done.</summary>
    public Dictionary<string, ItemUses>? ByApp { get; private set; }

    /// <summary>Read again after a scan, the last read showing meanwhile.</summary>
    public bool Reading { get; private set; }

    /// <summary>Calls <paramref name="show"/> with what is read: at once when there is something, and again when a read ends. The first time, <paramref name="host"/> shows a loading line.</summary>
    public void Read(ContentControl host, Action show)
    {
        _show = show;
        if (ReferenceEquals(_of, x.S.Items))
        {
            if (ByApp != null)
            {
                show();
            }
            else
            {
                host.Content = Busy.Loading(T.Get("uses.reading"));   // still read for another page
            }

            return;
        }

        _of = x.S.Items;
        var scan = _of;
        var defs = x.ShownDefs.Where(ItemUseReader.Supports).ToList();
        var projects = x.S.Projects.ToList();
        var archive = x.Archive;
        Reading = true;
        if (ByApp != null)
        {
            show();
        }

        Busy.Into(ByApp == null ? host : new ContentControl(), T.Get("uses.reading"), ct => Read(defs, projects, archive, ct), read =>
        {
            if (ReferenceEquals(scan, x.S.Items))
            {
                _of = scan;
                ByApp = read;
                Reading = false;
                _show?.Invoke();
            }

            return new Panel();
        });
    }

    /// <summary>The page <paramref name="show"/> draws was left: nothing here keeps it in memory.</summary>
    public void Forget(Action? show)
    {
        if (ReferenceEquals(_show, show))
        {
            _show = null;
        }
    }

    /// <summary>The days that come from the archive alone: of one app, or of every app read.</summary>
    public HashSet<DateOnly> Kept(string? app)
    {
        var read = (ByApp ?? []).Where(l => app == null || l.Key == app).Select(l => l.Value.Kept).ToList();
        return read.Count == 0 ? [] : [.. read.SelectMany(k => k).Distinct().Where(d => read.TrueForAll(k => k.Contains(d)))];
    }

    private Dictionary<string, ItemUses> Read(List<AppDefinition> defs, List<string> projects, UsageArchive? archive, CancellationToken ct)
    {
        try
        {
            return defs.ToDictionary(d => d.Id, d => ItemUseReader.Read(d, projects, archive, DateTime.Now, ct));
        }
        catch
        {
            _of = null;   // the next visit reads again; Retry does now
            throw;
        }
    }
}
