// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using AiStackprint.Services;

using Avalonia.Controls;
using Avalonia.Controls.Documents;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>
/// The Files card grouped as the apps' side menus group sessions: a project with its sessions under it, newest project first; Chats for sessions
/// in no project; Other (logs that are no session, closed at first) last. A click on a group folds it.
/// </summary>
internal partial class LogsView
{
    private const string Other = "other";

    private readonly HashSet<string> _folded = [];   // groups turned from how they start: open, Other closed

    private static string GroupKey(string? folder) => folder ?? Other;

    private bool IsOpen(string key) => (key == Other) == _folded.Contains(key);

    /// <summary>Opens the group of <paramref name="f"/>, so its row can be shown.</summary>
    private void Unfold(LogFile f)
    {
        var key = GroupKey(SessionFolder.Of(f));
        if (!IsOpen(key) && !_folded.Remove(key))
        {
            _folded.Add(key);
        }
    }

    private IEnumerable<TableRow> Grouped(AppDefinition def, List<LogFile> shown, Dictionary<string, string?> folders)
    {
        var groups = shown.GroupBy(f => GroupKey(folders[f.Path])).OrderBy(g => g.Key == Other).ToList();   // the files are newest first, and so are the groups
        static string Short(string key) => key == Other ? T.Get("logs.otherFolder") : key == SessionFolder.Chat ? T.Get("logs.chats") : Path.GetFileName(key);
        var twice = groups.GroupBy(g => Short(g.Key), StringComparer.OrdinalIgnoreCase).Where(n => n.Count() > 1).Select(n => n.Key).ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var g in groups)
        {
            var key = g.Key;
            var open = IsOpen(key);
            var name = Short(key);
            if (twice.Contains(name))
            {
                name += $" ({Path.GetFileName(Path.GetDirectoryName(key))})";   // two folders of one name: said apart by the folder above
            }

            var motion = "logs:" + key;
            var title = Row(Motion.Chevron(Icon("chevron_down", IconSize.S).Themed(TextElement.ForegroundProperty, Muted), motion, open),
                Title(name, TextSize.Body), Txt($"{g.Count()}", TextSize.Description, false, Muted).With(t => t.Margin = new Avalonia.Thickness(Space.S, 0, 0, 0)));
            if (key != Other && key != SessionFolder.Chat)
            {
                ToolTip.SetTip(title, key);
            }

            Grid.SetColumnSpan(title, 4);   // the group title runs across the table
            yield return new TableRow([title, new Panel(), new Panel(), new Panel()], () =>
            {
                if (!_folded.Remove(key))
                {
                    _folded.Add(key);
                }

                Motion.Turn(motion);
                FillTable(def);
            });
            if (open)
            {
                var opened = Motion.Turned(motion);   // its rows fade in as the group opens
                foreach (var f in g)
                {
                    var row = FileRow(def, f);
                    yield return opened ? row with { Enter = true } : row;
                }
            }
        }
    }
}
