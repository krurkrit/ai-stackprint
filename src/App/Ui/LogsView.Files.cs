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
        var cols = new[] { new Col("", "32"), new Col(named || grouped ? "Session" : "Updated", "*"), new Col("Size", "76", true), new Col("", "40") };
        var table = Table.Build(cols, grouped ? Grouped(def, shown, folders) : shown.Select(f => FileRow(def, f)),
            "No log files found." + (def.Logs.Any(l => l.Level == "Project") && x.S.Projects.Count == 0 ? " This app logs per project: add a project folder." : ""));
        var rest = _files.Count - shown.Count;
        _table.Content = rest == 0 ? table : new StackPanel
        {
            Spacing = Space.M,
            Children = { table, Btn($"Show {Math.Min(rest, RowsStep)} more ({rest} older not shown)", () =>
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
        var when = f.Modified.ToString("yyyy-MM-dd HH:mm");
        var what = f.Label + " · " + Path.GetFileName(f.Path);
        var name = _names.Of(f.Path);
        return new TableRow(
        [
            check, name == null ? Table.NameDesc(when, what) : Table.NameDesc(name, when + " · " + what),   // people know the app's name for it, else when; not the file name
            Txt(LogViewer.Size(f.Size), TextSize.TableCell),
            IconBtn("delete", "Move to Recycle Bin / Trash", () => Delete([f]))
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
            await Dialogs.Message(x.Owner, "Delete logs", "No files selected.");
            return;
        }
        var active = files.Where(LogTrash.IsActive).ToList();
        var msg = $"Move {ReadableLog.Plural(files.Count, "file")} ({LogViewer.Size(files.Sum(f => f.Size))}) to the {(OperatingSystem.IsWindows() ? "Recycle Bin" : "Trash")}? You can restore them from there.";
        if (files.Any(f => LogParsers.Find(f.Format) != null))
        {
            msg += "\nSession logs also disappear from the app's resume/history list.";
        }

        if (active.Count > 0)
        {
            msg += $"\n{ReadableLog.Plural(active.Count, "file")} changed in the last minute and may still be in use by an open session.";
        }

        msg += "\n\n" + string.Join("\n", files.Take(8).Select(f => Path.GetFileName(f.Path))) + (files.Count > 8 ? $"\n… and {files.Count - 8} more" : "");
        if (!await Dialogs.Confirm(x.Owner, "Delete logs", msg, "Move to " + (OperatingSystem.IsWindows() ? "Recycle Bin" : "Trash"), true))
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
            await Dialogs.Message(x.Owner, "Some files were not deleted", string.Join("\n", failed.Select(f => $"{Path.GetFileName(f.Path)}: {f.Reason}")));
        }

        x.Go("Logs:" + _app);
    }
}
