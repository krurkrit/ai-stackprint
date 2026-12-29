// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Globalization;

using AiStackprint.Services;

using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Layout;
using Avalonia.Media;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

internal partial class HistoryView
{
    /// <summary>The icon and the Change column's label of a <see cref="ChangeKind"/> (an unknown kind shows as it is).</summary>
    internal static (string Icon, string Label) Kind(string kind) => kind switch
    {
        ChangeKind.Config => ("settings", T.Get("history.kind.config")),
        ChangeKind.SkillAdd => ("sparkle", T.Get("history.kind.skillAdd")),
        ChangeKind.SkillRemove => ("delete", T.Get("history.kind.skillRemove")),
        ChangeKind.SkillUpdate => ("arrow_circle_up", T.Get("history.kind.skillUpdate")),
        ChangeKind.Sync => ("agents_sync", T.Get("history.kind.sync")),
        ChangeKind.Import => ("arrow_swap", T.Get("history.kind.import")),
        ChangeKind.Trash => ("delete", OperatingSystem.IsWindows() ? T.Get("history.kind.recycleBin") : T.Get("history.kind.trash")),
        ChangeKind.PluginInstall => ("puzzle_piece", T.Get("history.kind.pluginInstall")),
        ChangeKind.PluginRemove => ("puzzle_piece", T.Get("history.kind.pluginRemove")),
        ChangeKind.PluginUpdate => ("puzzle_piece", T.Get("history.kind.pluginUpdate")),
        ChangeKind.ServerRemove => ("server", T.Get("history.kind.serverRemove")),
        ChangeKind.AppUpdate => ("arrow_circle_up", T.Get("history.kind.appUpdate")),
        ChangeKind.VersionChange => ("arrow_reset", T.Get("history.kind.versionChange")),
        ChangeKind.Restore => ("arrow_reset", T.Get("history.kind.restore")),
        _ => ("archive", kind)
    };

    private static string SizeText(long bytes) => T.Get("history.size", ("size", LogViewer.Size(bytes)), ("folder", DataFolder.Backups));

    /// <summary>"Today", "Yesterday", "Mon 14 Dec" (with the year when it is not this year).</summary>
    internal static string Day(DateTime day, DateTime today) =>
        day == today ? T.Get("date.today") : day == today.AddDays(-1) ? T.Get("date.yesterday") : T.Date(day, day.Year == today.Year ? "date.weekday" : "date.weekdayYear");

    private Control Cards()
    {
        var d = _data!;
        _size.Text = SizeText(d.Size);
        var words = _query.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var searched = d.Rows.Where(r => words.All(w => Text(r).Contains(w, StringComparison.OrdinalIgnoreCase))).ToList();
        var shown = Bar().Apply(searched, d.Rows);
        var cards = new StackPanel { Spacing = Space.L };
        if (d.Rows.Count == 0 && d.Older.Count == 0)
        {
            cards.Children.Add(Note(T.Get("history.empty")));
        }
        else if (shown.Count == 0 && d.Rows.Count > 0)
        {
            cards.Children.Add(Note(T.Get("common.noMatch")));
        }

        Col[] cols = [Cols.Fixed(T.Get("history.column.when"), Widths.ColCount), Cols.Fixed(T.Get("filter.change"), Widths.ColChange), Cols.App(), new(T.Get("history.column.what"), "3*"), new(T.Get("filter.now"), "2*"), Cols.Fixed("", Widths.ColRestore, true)];
        var today = DateTime.Today;
        foreach (var g in shown.GroupBy(r => r.Change.When.Date))
        {
            var rows = g.Select(r => (Func<TableRow>)(() => ChangeRow(r))).ToList();
            cards.Children.Add(Section("history", Day(g.Key, today) + $" · {g.Count():N0}", Table.Virtual(cols, rows)));
        }

        if (d.Older.Count > 0 && Bar().AtStart)
        {
            cards.Children.Add(OlderCard(d.Older));
        }

        return cards;
    }

    /// <summary>A card with an info icon and a text that wraps (in a horizontal stack it would run past the card's edge).</summary>
    private static Border Note(string text)
    {
        var icon = Icon("info", IconSize.M).Themed(TextElement.ForegroundProperty, Muted);
        icon.Margin = new Avalonia.Thickness(0, 0, Space.M, 0);
        icon.VerticalAlignment = VerticalAlignment.Top;
        DockPanel.SetDock(icon, Dock.Left);
        return Card(new DockPanel { Children = { icon, Txt(text, TextSize.Body).With(t => t.TextWrapping = TextWrapping.Wrap) } });
    }

    private TableRow ChangeRow(Row r)
    {
        var c = r.Change;
        var (icon, label) = Kind(c.Kind);
        var warn = Now(r) == Changed;
        Control[] cells =
        [
            Txt(c.When.ToString("t", CultureInfo.CurrentCulture), TextSize.Body),
            Row(Icon(icon, IconSize.S).Themed(TextElement.ForegroundProperty, Muted), Txt(label, TextSize.Description)),
            Txt(c.Apps, TextSize.Body, true),
            new StackPanel { Children = { Txt(c.Item, TextSize.Body, true), Txt(c.What, TextSize.Description, false, Muted).With(t => t.TextWrapping = TextWrapping.Wrap) } },
            NowCell(T.Get(r.Why ?? Phrase.Of("history.unchanged")), warn),
            Actions(r)
        ];
        return new TableRow(cells, () => Details(r));
    }

    /// <summary>The Now column: the reason wraps beside its warning icon (a horizontal stack would not let it wrap).</summary>
    private static DockPanel NowCell(string text, bool warn)
    {
        var cell = new DockPanel();
        if (warn)
        {
            var icon = Icon("warning", IconSize.S).Themed(TextElement.ForegroundProperty, WarningMark);
            icon.Margin = new Avalonia.Thickness(0, 0, Space.XS, 0);
            icon.VerticalAlignment = VerticalAlignment.Top;
            DockPanel.SetDock(icon, Dock.Left);
            cell.Children.Add(icon);
        }

        cell.Children.Add(Txt(text, TextSize.Description, false, warn ? WarningKey : Muted).With(t => t.TextWrapping = TextWrapping.Wrap));
        return cell;
    }

    /// <summary>Restore… (disabled, with the reason, when it cannot) and the backup folder; nothing for a change that kept no backup.</summary>
    private Control Actions(Row r)
    {
        if (Now(r) == NoBackup)
        {
            return new Panel();
        }

        var restore = Btn(T.Get("history.restore"), () => Restore(r.Change), false, "arrow_reset").With(b => b.IsEnabled = r.Why == null);
        if (r.Why != null)
        {
            ToolTip.SetTip(restore, T.Get(r.Why));
        }

        var folder = IconBtn("folder_open", T.Get("history.openOne"), () => PathUtil.OpenFolder(r.Change.Folder));
        return new StackPanel { Orientation = Orientation.Horizontal, Spacing = Space.XS, HorizontalAlignment = HorizontalAlignment.Right, Children = { restore, folder } };
    }

    /// <summary>The backups kept before records existed: date, what kind, what it holds, and Open folder (where they came from is not known).</summary>
    private static Border OlderCard(IReadOnlyList<OlderBackup> older)
    {
        Col[] cols = [Cols.Fixed(T.Get("history.column.when"), Widths.ColType), Cols.Fixed(T.Get("filter.change"), Widths.ColChange), Cols.Name(T.Get("history.column.what")), Cols.Button()];
        var rows = older.Select(o => (Func<TableRow>)(() => new TableRow(
        [
            Txt(T.Date(o.When, "date.dayMonthYear"), TextSize.Body),
            Txt(Kind(o.Kind).Label, TextSize.TableCell, false, Muted),
            Txt(o.Name, TextSize.Body, true).With(t => t.TextTrimming = TextTrimming.CharacterEllipsis),
            Btn(T.Get("common.openFolder"), () => PathUtil.OpenFolder(o.Folder), false, "folder_open").With(b => b.HorizontalAlignment = HorizontalAlignment.Right)
        ], () => PathUtil.OpenFolder(o.Folder)))).ToList();
        var note = Txt(T.Get("history.older.note"),
            TextSize.Description, false, Muted).With(t => t.TextWrapping = TextWrapping.Wrap);
        return Section("archive", T.Get("history.older") + $" · {older.Count:N0}", new StackPanel { Spacing = Space.M, Children = { note, Table.Virtual(cols, rows) } });
    }
}
