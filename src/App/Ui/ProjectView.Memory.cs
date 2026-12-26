// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

using Avalonia.Controls;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>The Memory tab: what Claude Code wrote down for itself about this project (<see cref="ClaudeMemory"/>). Only for a project that uses Claude Code; read-only.</summary>
internal partial class ProjectView
{
    private const string ClaudeCode = "claude-code";

    private string? _note;   // the note shown, by path

    private static (string Name, string Header)[] MemoryTab(string project, IReadOnlySet<string> chosen) =>
        chosen.Contains(ClaudeCode) ? [("Memory", T.Get("project.tab.memory", ("number", ClaudeMemory.Count(ClaudeMemory.Folder(project, PathUtil.Home)))))] : [];

    private Border Memory(string project)
    {
        var folder = ClaudeMemory.Folder(project, PathUtil.Home);
        var host = new ContentControl();
        Busy.Into(host, T.Get("project.memory.reading"), _ =>
        {
            var notes = ClaudeMemory.Read(folder);
            return (Notes: notes, Loaded: notes.Find(n => n.Index) is { } index ? ClaudeMemory.Loaded(index.Path) : 0);
        }, m => MemoryBody(folder, m.Notes, m.Loaded));
        return Section("brain_circuit", T.Get("project.memory.title"), host, Directory.Exists(folder) ? [Btn(T.Get("common.openFolder"), () => PathUtil.OpenFolder(folder), false, "folder_open")] : []);
    }

    private Control MemoryBody(string folder, List<ClaudeNote> notes, int loaded)
    {
        if (notes.Count == 0)
        {
            return Txt(T.Get("project.memory.none"), TextSize.Description, false, Muted);
        }

        var list = PreviewList.Build([.. notes.Select(n => new PreviewList.Entry(n.Path, n.Name, n.Type,
            () => Txt(string.Join(" · ", new[] { n.Index ? T.Get("project.memory.isIndex") : n.Description, T.Get("common.lines", ("count", n.Lines)) }.Where(t => t.Length > 0)), TextSize.Description, false, Muted), n.Modified))],
            _note, path => _note = path);
        var about = T.Get("project.memory.about", ("folder", KeysTable.Short(folder)));
        if (notes.Find(n => n.Index) is { } index)
        {
            about = T.Get("project.memory.index", ("loaded", loaded), ("lines", index.Lines), ("most", ClaudeMemory.MostLines), ("about", about));
        }

        return new StackPanel { Spacing = Space.L, Children = { list, Txt(about, TextSize.Description, false, Muted) } };
    }
}
