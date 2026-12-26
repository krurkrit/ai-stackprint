// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using AiStackprint.Services;

using Avalonia.Controls;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>The Files card: the list (newest first, a page at a time), opening a file in the viewer, and deleting to the Recycle Bin / Trash.</summary>
internal partial class LogsView
{
    private void FillTable(AppDefinition def)
    {
        var shown = _files.Take(Math.Max(_rows, _files.FindIndex(f => f.Path == _file?.Path) + 1)).ToList();   // newest first; the open file is always listed
        var named = shown.Any(f => _names.Of(f.Path) != null);
        var folders = shown.ToDictionary(f => f.Path, SessionFolder.Of);
        var grouped = folders.Values.Any(v => v != null);   // text logs only: a plain list
        var cols = new[] { new Col("", "32"), new Col(named || grouped ? T.Get("usage.session") : T.Get("logs.updated"), "*"), new Col(T.Get("item.size"), "76", true), new Col("", "40") };
        var table = Table.Build(cols, grouped ? Grouped(def, shown, folders) : shown.Select(f => FileRow(def, f)),
            def.Logs.Any(l => l.Level == "Project") && x.S.Projects.Count == 0 ? T.Get("logs.none.project") : T.Get("logs.none"));
        var rest = _files.Count - shown.Count;
        _table.Content = rest == 0 ? table : new StackPanel
        {
            Spacing = Space.M,
            Children = { table, Btn(T.Get("logs.showMore", ("number", Math.Min(rest, RowsStep)), ("rest", rest)), () =>
            {
                _rows += RowsStep;
                FillTable(def);
            }) }
        };
    }

    private TableRow FileRow(AppDefinition def, LogFile f)
    {
        var check = new CheckBox { IsChecked = _checked.Contains(f.Path) };
        check.IsCheckedChanged += (_, _) =>
        {
            if (check.IsChecked == true)
            {
                _checked.Add(f.Path);
            }
            else
            {
                _checked.Remove(f.Path);
            }
        };
        var when = T.Date(f.Modified, "date.sortable");
        var what = f.Label + " · " + Path.GetFileName(f.Path);
        var name = _names.Of(f.Path);
        return new TableRow(
        [
            check, name == null ? Table.NameDesc(when, what) : Table.NameDesc(name, when + " · " + what),   // people know the app's name for it, else when; not the file name
            Txt(LogViewer.Size(f.Size), TextSize.TableCell),
            IconBtn("delete", T.Get("logs.delete.tip"), () => Delete([f]))
        ], () => Open(def, f), f.Path == _file?.Path);
    }

    /// <summary>Rows built at first: an app can have hundreds of log files, and every row is several controls rebuilt on each change the watcher sees.</summary>
    private const int RowsStep = 50;
    private int _rows = RowsStep;

    /// <summary>The --perf run: opens a file of the app (its largest session) as a click on it would.</summary>
    internal void OpenForPerf(AppDefinition def, LogFile f) => Open(def, f);

    /// <summary>The --perf run: searches the open file (its whole session in Conversation) or every file of the app.</summary>
    internal void SearchForPerf(string text, bool allFiles) => _viewer.SearchForPerf(text, allFiles);

    /// <summary>A click on a file: the selection moves and only the viewer changes, so the page stays where it is.</summary>
    private void Open(AppDefinition def, LogFile f) => Open(def, f, false);

    /// <param name="reveal">A search result opened it: the Files list scrolls to the file.</param>
    private void Open(AppDefinition def, LogFile f, bool reveal)
    {
        if (f.Path == _file?.Path)
        {
            if (reveal)
            {
                Table.RevealSelected(_table);
            }

            return;
        }

        _file = f;
        if (reveal)
        {
            Unfold(f);
        }

        if (f.Path != _files.FirstOrDefault()?.Path)
        {
            _viewer.Follow = false;   // an older file: stop following (the switch's handler sees no change)
            _follow?.IsChecked = false;
        }

        FillTable(def);
        _viewerHost.Content = _viewer.Build(_file, () => x.Go("Logs:" + _app));
        if (reveal)
        {
            Table.RevealSelected(_table);
        }
    }

    private void Delete(List<LogFile> files) => Fire.Forget(DeleteAsync(files));

    private async Task DeleteAsync(List<LogFile> files)
    {
        if (files.Count == 0)
        {
            await Dialogs.Message(x.Owner, T.Get("logs.delete.title"), T.Get("logs.delete.noneSelected"));
            return;
        }
        var active = files.Where(LogTrash.IsActive).ToList();
        var msg = OperatingSystem.IsWindows() ? T.Get("logs.delete.bin", ("count", files.Count), ("size", LogViewer.Size(files.Sum(f => f.Size))))
            : T.Get("logs.delete.trash", ("count", files.Count), ("size", LogViewer.Size(files.Sum(f => f.Size))));
        if (files.Any(f => LogParsers.Find(f.Format) != null))
        {
            msg += "\n" + T.Get("logs.delete.history");
        }

        if (active.Count > 0)
        {
            msg += "\n" + T.Get("logs.delete.active", ("count", active.Count));
        }

        msg += "\n\n" + string.Join("\n", files.Take(8).Select(f => Path.GetFileName(f.Path))) + (files.Count > 8 ? "\n" + T.Get("dashboard.changes.more", ("number", files.Count - 8)) : "");
        if (!await Dialogs.Confirm(x.Owner, T.Get("logs.delete.title"), msg, OperatingSystem.IsWindows() ? T.Get("logs.delete.to.bin") : T.Get("logs.delete.to.trash"), true))
        {
            return;
        }

        var (moved, failed) = LogTrash.Delete(files.Select(f => f.Path), _files);
        _checked.ExceptWith(moved);
        if (moved.Count > 0)
        {
            var gone = files.Where(f => moved.Contains(f.Path)).ToList();
            var names = string.Join(", ", gone.Take(3).Select(f => Path.GetFileName(f.Path))) + (gone.Count > 3 ? $" and {gone.Count - 3} more" : "");
            ChangeBackups.Note(DataFolder.Backups, ChangeKind.Trash, new ChangeNote(_app == null ? "" : x.AppName(_app), $"{ReadableLog.Plural(gone.Count, "file")} · {LogViewer.Size(gone.Sum(f => f.Size))}", names), DateTime.Now);
        }

        if (failed.Count > 0)
        {
            await Dialogs.Message(x.Owner, T.Get("logs.delete.failed"), string.Join("\n", failed.Select(f => $"{Path.GetFileName(f.Path)}: {T.Get(f.Reason)}")));
        }

        x.Go("Logs:" + _app);
    }
}
