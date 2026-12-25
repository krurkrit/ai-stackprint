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
        chosen.Contains(ClaudeCode) ? [("Memory", $"Memory · {ClaudeMemory.Count(ClaudeMemory.Folder(project, PathUtil.Home)):N0}")] : [];

    private Border Memory(string project)
    {
        var folder = ClaudeMemory.Folder(project, PathUtil.Home);
        var host = new ContentControl();
        Busy.Into(host, "Reading its memory…", _ =>
        {
            var notes = ClaudeMemory.Read(folder);
            return (Notes: notes, Loaded: notes.Find(n => n.Index) is { } index ? ClaudeMemory.Loaded(index.Path) : 0);
        }, m => MemoryBody(folder, m.Notes, m.Loaded));
        return Section("brain_circuit", "Claude Code's memory", host, Directory.Exists(folder) ? [Btn("Open folder", () => PathUtil.OpenFolder(folder), false, "folder_open")] : []);
    }

    private Control MemoryBody(string folder, List<ClaudeNote> notes, int loaded)
    {
        if (notes.Count == 0)
        {
            return Txt("Claude Code has written nothing down about this project yet. It keeps notes for itself when it learns something to remember, or when you ask it to.", TextSize.Description, false, Muted);
        }

        var list = PreviewList.Build([.. notes.Select(n => new PreviewList.Entry(n.Path, n.Name, n.Type,
            () => Txt(string.Join(" · ", new[] { n.Index ? "Index, loaded at each start" : n.Description, n.Lines == 1 ? "1 line" : $"{n.Lines:N0} lines" }.Where(t => t.Length > 0)), TextSize.Description, false, Muted), n.Modified))],
            _note, path => _note = path);
        var about = (notes.Find(n => n.Index) is { } index ? $"Index: {loaded:N0} of its {index.Lines:N0} lines are loaded at launch (at most {ClaudeMemory.MostLines} lines or 25 KB). " : "")
            + $"Notes Claude Code wrote for itself about this project, in {KeysTable.Short(folder)}. Read-only here.";
        return new StackPanel { Spacing = Space.L, Children = { list, Txt(about, TextSize.Description, false, Muted) } };
    }
}
