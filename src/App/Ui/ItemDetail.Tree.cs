// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Layout;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>The Content tab's file list as a tree: folders first, closed until clicked; the folders above the open file are open.</summary>
internal partial class ItemDetail
{
    private static readonly StringComparer _paths = OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal;
    private readonly HashSet<string> _openFolders = new(_paths);   // relative paths, kept while the same item shows

    /// <summary>Opens the folders that hold <paramref name="file"/>, so its row shows.</summary>
    private void Reveal(string? file)
    {
        for (var dir = Path.GetDirectoryName(Rel(file)); !string.IsNullOrEmpty(dir); dir = Path.GetDirectoryName(dir))
        {
            _openFolders.Add(dir);
        }
    }

    private Control FileTree()
    {
        // a command or agent is one file among its neighbours: only it (and a file it links to) is listed
        var files = HasFolder ? SkillDoc.Files(Root) : [];
        foreach (var f in new[] { MainFile, Current }.OfType<string>())
        {
            // the open file always has a row, also one the listing leaves out (a dot folder, past its limit)
            if (File.Exists(f) && !files.Any(l => _paths.Equals(l.Rel, Rel(f))))
            {
                files.Add((Rel(f), new FileInfo(f).Length));
            }
        }

        _tree = null;
        if (!HasFolder && files.Count <= 1)
        {
            return new Panel();   // nothing to choose between: the buttons alone
        }

        if (files.Count == 0)
        {
            return Txt(T.Get("item.noFiles"), TextSize.Description, false, Muted);
        }

        var scroll = new ScrollViewer { MaxHeight = Heights.ViewerL, VerticalAlignment = VerticalAlignment.Top };
        void Fill() => scroll.Content = Table.Build([new Col(T.Get("item.files"), "*")], TreeRows(files, "", 0, Fill));
        Fill();
        _tree = scroll;
        return scroll;
    }

    /// <summary>The rows directly in <paramref name="folder"/> ("" = the root), each open folder followed by its own.</summary>
    private IEnumerable<TableRow> TreeRows(List<(string Rel, long Size)> files, string folder, int depth, Action changed)
    {
        var prefix = folder == "" ? "" : folder + Path.DirectorySeparatorChar;
        var inside = files.Where(f => f.Rel.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)).Select(f => (f.Rel, f.Size, Tail: f.Rel[prefix.Length..])).ToList();
        foreach (var name in inside.Where(f => f.Tail.Contains(Path.DirectorySeparatorChar))
            .Select(f => f.Tail[..f.Tail.IndexOf(Path.DirectorySeparatorChar)]).Distinct(_paths).Order(StringComparer.OrdinalIgnoreCase))
        {
            var path = prefix + name;
            var open = _openFolders.Contains(path);
            var chevron = Motion.Chevron(Icon("chevron_down", IconSize.S).Themed(TextElement.ForegroundProperty, Muted), "tree:" + Path.Combine(Root, path), open);
            yield return new TableRow([TreeCell(depth, chevron, "folder", name)], () =>
            {
                if (!_openFolders.Remove(path))
                {
                    _openFolders.Add(path);
                }

                changed();
            });
            if (open)
            {
                foreach (var row in TreeRows(files, path, depth + 1, changed))
                {
                    yield return row;
                }
            }
        }

        foreach (var f in inside.Where(f => !f.Tail.Contains(Path.DirectorySeparatorChar)).OrderBy(f => f.Tail, StringComparer.OrdinalIgnoreCase))
        {
            var full = Path.Combine(Root, f.Rel);
            var cell = TreeCell(depth, new Border { Width = IconSize.S }, "document", f.Tail);
            ToolTip.SetTip(cell, $"{f.Rel} · {LogViewer.Size(f.Size)}");
            yield return new TableRow([cell], () => Open(full), _paths.Equals(full, Current));
        }
    }

    private static DockPanel TreeCell(int depth, Control lead, string icon, string name)
    {
        var cell = new DockPanel { Margin = new Thickness(depth * Space.XL, 0, 0, 0) };
        foreach (var c in new[] { lead, Icon(icon, IconSize.S).Themed(TextElement.ForegroundProperty, Muted) })
        {
            c.Margin = new Thickness(0, 0, Space.S, 0);
            c.VerticalAlignment = VerticalAlignment.Center;
            DockPanel.SetDock(c, Dock.Left);
            cell.Children.Add(c);
        }

        cell.Children.Add(Mono(ItemBrowser.Breakable(name)));
        return cell;
    }
}
