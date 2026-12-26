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
    private static readonly string[] _kinds = ["Command", "Agent", "Skill", "Plugin", "Settings", "MCP servers", "Instructions", "Ignore", "Hooks"];

    private static string Count(string kind, int n) => kind switch
    {
        "Command" => T.Get("item.part.commands", ("count", n)),
        "Agent" => T.Get("item.part.agents", ("count", n)),
        "Skill" => T.Get("item.part.skills", ("count", n)),
        "Plugin" => T.Get("update.count.plugin", ("count", n)),
        "Settings" => T.Get("folders.settings", ("count", n)),
        "MCP servers" => T.Get("folders.mcp", ("count", n)),
        "Instructions" => T.Get("folders.instructions", ("count", n)),
        "Ignore" => T.Get("folders.ignore", ("count", n)),
        "Hooks" => T.Get("folders.hooks", ("count", n)),
        _ => n + " " + kind
    };

    /// <summary>"3 commands · 1 agent · 4 other files".</summary>
    public static string Inside(AiFolder f)
    {
        var parts = _kinds.Where(k => f.Counts.GetValueOrDefault(k) > 0).Select(k => Count(k, f.Counts[k])).ToList();
        var other = f.Files - f.Counts.Values.Sum();
        if (other > 0)
        {
            parts.Add(f.Capped ? T.Get("folders.otherMore", ("number", other)) : T.Get("folders.other", ("number", other)));
        }

        return parts.Count == 0 ? T.Get("folders.empty") : string.Join(" · ", parts);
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
            IconBtn("folder_open", T.Get("common.openFolder"), () => PathUtil.OpenFolder(f.Path))
        ]));
        var table = Table.Build([Cols.Name(T.Get("history.details.folder"), "1*"), new Col(T.Get("kind.apps"), "2*"), new Col(T.Get("folders.inside"), "3*"), Cols.Count(T.Get("item.files")), Cols.Count(T.Get("item.size")), Cols.Action()], rows, T.Get("folders.none"));
        return Section("folder", T.Get("folders.title"), table);
    }

    /// <summary>The commands and agents that apply in the project (its own and user- and system-level ones).</summary>
    public static Border Parts(List<Item> applying)
    {
        var parts = applying.Where(i => i.Kind is "Command" or "Agent").OrderBy(i => i.Name, StringComparer.OrdinalIgnoreCase).ThenBy(i => i.Source, StringComparer.OrdinalIgnoreCase).ThenBy(i => Array.IndexOf(Levels.Order, i.Level)).ThenBy(i => i.Kind)
            .Select(i => new TableRow(
            [
                Txt(i.Name, TextSize.Body, true), Txt(i.Source, TextSize.TableCell), AppDetailView.LevelCell(i), Txt(ItemNames.Kind(i.Kind), TextSize.TableCell), Txt(i.Description, TextSize.TableCell, false, Muted),
                IconBtn("open", T.Get("common.openFile"), () => PathUtil.OpenFile(i.Path))
            ])).ToList();
        var list = Table.Build([Cols.Name(T.Get("column.name"), "1.4*"), Cols.App(), Cols.Level(), Cols.Type(), new Col(T.Get("item.description"), "3*"), Cols.Action()], parts, T.Get("folders.parts.none"));
        return Section("prompt", T.Get("project.tab.commands", ("number", parts.Count)), list);
    }
}
