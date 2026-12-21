// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Models;
using AiStackprint.Services;

using Avalonia.Controls;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>Project page: the AI folders in the project (.claude, .cursor …) with what is inside, and the commands and agents that apply here.</summary>
internal static class AiFoldersSection
{
    private static readonly (string Key, string One, string Many)[] _words =
    [
        ("Command", "command", "commands"), ("Agent", "agent", "agents"), ("Skill", "skill", "skills"), ("Plugin", "plugin", "plugins"),
        ("Settings", "settings file", "settings files"), ("MCP servers", "MCP file", "MCP files"), ("Instructions", "instruction file", "instruction files"), ("Ignore", "ignore file", "ignore files"), ("Hooks", "hook file", "hook files")
    ];

    /// <summary>"3 commands · 1 agent · 4 other files".</summary>
    public static string Inside(AiFolder f)
    {
        var parts = _words.Where(w => f.Counts.GetValueOrDefault(w.Key) > 0).Select(w => f.Counts[w.Key] == 1 ? $"1 {w.One}" : $"{f.Counts[w.Key]} {w.Many}").ToList();
        var other = f.Files - f.Counts.Values.Sum();
        if (other > 0)
        {
            parts.Add($"{other}{(f.Capped ? "+" : "")} other");
        }

        return parts.Count == 0 ? "Empty" : string.Join(" · ", parts);
    }

    /// <summary>The project's AI folders (.claude, .codex, …) of the apps it uses: what is inside, how many files and how big.</summary>
    public static Border Folders(Ctx x, string project, IReadOnlySet<string> chosen)
    {
        var defs = x.S.Defs.Where(d => ProjectApps.Uses(chosen, d.Id, x.S) && x.ShownApps.Any(a => a.Id == d.Id)).ToList();
        var folders = AiFolders.List(project, defs, x.S.Items);
        var rows = folders.Select(f => new TableRow(
        [
            Mono(f.Name), Txt(string.Join(", ", f.Apps), TextSize.TableCell, false, Muted), Txt(Inside(f), TextSize.TableCell),
            Txt(f.Capped ? $"{f.Files}+" : f.Files.ToString(), TextSize.TableCell), Txt(LogViewer.Size(f.Bytes), TextSize.TableCell, false, Muted),
            IconBtn("folder_open", "Open folder", () => PathUtil.OpenFolder(f.Path))
        ]));
        var table = Table.Build([Cols.Name("Folder", "1*"), new Col("Apps", "2*"), new Col("Inside", "3*"), Cols.Count("Files"), Cols.Count("Size"), Cols.Action()], rows, "No AI folders in this project.");
        return Section("folder", "AI folders", table);
    }

    /// <summary>The commands and agents that apply in the project (its own and user- and system-level ones).</summary>
    public static Border Parts(List<Item> applying)
    {
        var parts = applying.Where(i => i.Kind is "Command" or "Agent").OrderBy(i => i.Name, StringComparer.OrdinalIgnoreCase).ThenBy(i => i.Source, StringComparer.OrdinalIgnoreCase).ThenBy(i => Array.IndexOf(Levels.Order, i.Level)).ThenBy(i => i.Kind)
            .Select(i => new TableRow(
            [
                Txt(i.Name, TextSize.Body, true), Txt(i.Source, TextSize.TableCell), AppDetailView.LevelCell(i), Txt(i.Kind, TextSize.TableCell), Txt(i.Description, TextSize.TableCell, false, Muted),
                IconBtn("open", "Open file", () => PathUtil.OpenFile(i.Path))
            ])).ToList();
        var list = Table.Build([Cols.Name("Name", "1.4*"), Cols.App(), Cols.Level(), Cols.Type(), new Col("Description", "3*"), Cols.Action()], parts, "No commands or agents apply here.");
        return Section("prompt", $"Commands and agents · {parts.Count}", list);
    }
}
