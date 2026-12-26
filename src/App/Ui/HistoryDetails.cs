// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

using Avalonia.Controls;
using Avalonia.Media;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>A History row's details: what changed, when, the files with their backup copies, the command, and Restore…, Open backup folder and Show file.</summary>
internal static class HistoryDetails
{
    private const int Listed = 20;   // files named; a dialog does not scroll

    /// <param name="why">Why it cannot be restored now, or null.</param>
    /// <param name="label">Its Change label ("Config file").</param>
    /// <param name="changed">Runs after a restore (the page reads the history again).</param>
    public static Task Show(Ctx x, ChangeRecord c, string? why, string label, Action changed)
    {
        Window? w = null;
        w = Build(c, why, label, () => Fire.Forget(RestoreAsync()));
        return w.ShowDialog(x.Owner);

        async Task RestoreAsync()
        {
            w?.Close();
            if (await ChangeRestore.AskAsync(x, c))
            {
                changed();
            }
        }
    }

    internal static Window Build(ChangeRecord c, string? why, string label, Action restore)
    {
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*"), ColumnSpacing = Space.L, RowSpacing = Space.M };
        void Line(string head, Control value)
        {
            grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            var h = Txt(head, TextSize.Description, false, Muted);
            Grid.SetRow(h, grid.RowDefinitions.Count - 1);
            Grid.SetRow(value, grid.RowDefinitions.Count - 1);
            Grid.SetColumn(value, 1);
            grid.Children.Add(h);
            grid.Children.Add(value);
        }

        static Control Text(string s, bool mono = false) => (mono ? Mono(s) : Txt(s, TextSize.Body)).With(t => t.TextWrapping = TextWrapping.Wrap);
        Line(T.Get("filter.change"), Text($"{label}: {c.What}"));
        Line(T.Get("history.column.when"), Text(T.Date(c.When, "date.full")));
        if (c.Apps != "")
        {
            Line(T.Get("column.app"), Text(c.Apps));
        }

        if (c.Command is { Count: > 0 } command)
        {
            Line(T.Get("history.details.command"), Text(string.Join(' ', command), true));
        }

        foreach (var e in c.Entries.Take(Listed))
        {
            Line(e.IsFolder ? T.Get("history.details.folder") : T.Get("column.file"), new StackPanel
            {
                Children = { Text(e.Path, true), Txt(e.Copy == null ? T.Get("history.details.nothing") : T.Get("history.details.backup", ("path", Path.Combine(c.Folder, e.Copy.Replace('/', Path.DirectorySeparatorChar)))), TextSize.Description, false, Muted).With(t => t.TextWrapping = TextWrapping.Wrap) }
            });
        }

        if (c.Entries.Count > Listed)
        {
            Line("", Text(T.Get("history.more", ("count", c.Entries.Count - Listed))));
        }

        Line(T.Get("filter.now"), Text(why ?? T.Get("history.details.unchanged")));
        var w = new Window();
        var buttons = new List<Button>();
        var backup = c.Entries.Count > 0 && c.Kind != ChangeKind.Trash;
        if (backup)
        {
            buttons.Add(Btn(T.Get("history.restore"), restore, false, "arrow_reset").With(b => b.IsEnabled = why == null));
            buttons.Add(Btn(T.Get("history.details.openFolder"), () => PathUtil.OpenFolder(c.Folder), false, "folder_open"));
        }

        if (c.Entries.Select(e => e.Path).FirstOrDefault(p => File.Exists(p) || Directory.Exists(p)) is { } shown)
        {
            buttons.Add(Btn(T.Get("history.details.showFile"), () => PathUtil.OpenFolder(Directory.Exists(shown) ? Path.GetDirectoryName(shown.TrimEnd('/', '\\'))! : shown)));
        }

        buttons.Add(Btn(T.Get("common.close"), w.Close, true).With(b => b.IsCancel = true));
        Dialogs.Chrome(w, c.Item, grid, Widths.DialogXL, [.. buttons]);
        return w;
    }
}
