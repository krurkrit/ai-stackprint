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
        ChangeKind.Config => ("settings", "Config file"),
        ChangeKind.SkillAdd => ("sparkle", "Added skill"),
        ChangeKind.SkillRemove => ("delete", "Removed skill"),
        ChangeKind.SkillUpdate => ("arrow_circle_up", "Updated skill"),
        ChangeKind.Sync => ("agents_sync", "Agents sync"),
        ChangeKind.Import => ("arrow_swap", "Imported"),
        ChangeKind.Trash => ("delete", "Logs to " + (OperatingSystem.IsWindows() ? "Recycle Bin" : "Trash")),
        ChangeKind.PluginInstall => ("puzzle_piece", "Added plugin"),
        ChangeKind.PluginRemove => ("puzzle_piece", "Removed plugin"),
        ChangeKind.PluginUpdate => ("puzzle_piece", "Updated plugin"),
        ChangeKind.AppUpdate => ("arrow_circle_up", "Updated app"),
        ChangeKind.VersionChange => ("arrow_reset", "Went back a version"),
        ChangeKind.Restore => ("arrow_reset", "Restored"),
        _ => ("archive", kind)
    };

    private static string SizeText(long bytes) => $"Backups take {LogViewer.Size(bytes)} in {DataFolder.Backups}";

    /// <summary>"Today", "Yesterday", "Mon 14 Dec" (with the year when it is not this year).</summary>
    internal static string Day(DateTime day, DateTime today) =>
        day == today ? "Today" : day == today.AddDays(-1) ? "Yesterday" : day.ToString(day.Year == today.Year ? "ddd d MMM" : "ddd d MMM yyyy", CultureInfo.CurrentCulture);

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
            cards.Children.Add(Note("Nothing yet. Each time AI Stackprint changes one of your files (removes a skill, saves a config, moves logs to the Trash, updates a skill, syncs agents or imports), it is listed here with its backup and Restore."));
        }
        else if (shown.Count == 0 && d.Rows.Count > 0)
        {
            cards.Children.Add(Note("Nothing matches. Clear the search or filters."));
        }

        Col[] cols = [Cols.Fixed("When", Widths.ColCount), Cols.Fixed("Change", Widths.ColApp), Cols.App(), new("What", "3*"), new("Now", "2*"), Cols.Fixed("", Widths.ColRestore, true)];
        var today = DateTime.Today;
        foreach (var g in shown.GroupBy(r => r.Change.When.Date))
        {
            var rows = g.Select(r => (Func<TableRow>)(() => ChangeRow(r))).ToList();
            cards.Children.Add(Section("history", $"{Day(g.Key, today)} · {g.Count():N0}", Table.Virtual(cols, rows)));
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
            NowCell(r.Why ?? "Unchanged since", warn),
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

        var restore = Btn("Restore…", () => Restore(r.Change), false, "arrow_reset").With(b => b.IsEnabled = r.Why == null);
        if (r.Why != null)
        {
            ToolTip.SetTip(restore, r.Why);
        }

        var folder = IconBtn("folder_open", "Open the backup folder", () => PathUtil.OpenFolder(r.Change.Folder));
        return new StackPanel { Orientation = Orientation.Horizontal, Spacing = Space.XS, HorizontalAlignment = HorizontalAlignment.Right, Children = { restore, folder } };
    }

    /// <summary>The backups kept before records existed: date, what kind, what it holds, and Open folder (where they came from is not known).</summary>
    private static Border OlderCard(IReadOnlyList<OlderBackup> older)
    {
        Col[] cols = [Cols.Fixed("When", Widths.ColType), Cols.Fixed("Change", Widths.ColApp), Cols.Name("What"), Cols.Button()];
        var rows = older.Select(o => (Func<TableRow>)(() => new TableRow(
        [
            Txt(o.When.ToString("d MMM yyyy", CultureInfo.CurrentCulture), TextSize.Body),
            Txt(Kind(o.Kind).Label, TextSize.TableCell, false, Muted),
            Txt(o.Name, TextSize.Body, true).With(t => t.TextTrimming = TextTrimming.CharacterEllipsis),
            Btn("Open folder", () => PathUtil.OpenFolder(o.Folder), false, "folder_open").With(b => b.HorizontalAlignment = HorizontalAlignment.Right)
        ], () => PathUtil.OpenFolder(o.Folder)))).ToList();
        var note = Txt("Kept before this list existed: where each came from was not recorded, so they cannot be put back from here. Open the folder to copy one back yourself.",
            TextSize.Description, false, Muted).With(t => t.TextWrapping = TextWrapping.Wrap);
        return Section("archive", $"Older backups · {older.Count:N0}", new StackPanel { Spacing = Space.M, Children = { note, Table.Virtual(cols, rows) } });
    }
}
