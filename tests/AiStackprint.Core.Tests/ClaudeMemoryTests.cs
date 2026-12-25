// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

using Xunit;

namespace AiStackprint.Core.Tests;

/// <summary>Claude Code's memory of a project, in a made-up home folder.</summary>
public sealed class ClaudeMemoryTests : IDisposable
{
    private readonly string _dir = Directory.CreateTempSubdirectory("memory-").FullName;
    private string Shop => Path.Combine(_dir, "work", "shop");

    public void Dispose() => Directory.Delete(_dir, true);

    private string Note(string start, string name, string text, int daysOld = 0)
    {
        var path = Path.Combine(ClaudeMemory.ProjectFolder(Path.Combine(_dir, ".claude"), start), "memory", name);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, text);
        File.SetLastWriteTime(path, DateTime.Now.AddDays(-daysOld));
        return path;
    }

    [Fact]
    public void The_index_comes_first_then_the_last_changed_with_type_and_description()
    {
        Note(Shop, "old.md", "---\nname: old\ndescription: An old one\ntype: user\n---\nText\n", 9);
        Note(Shop, "new.md", "---\nname: new\ndescription: Commit on main\nmetadata:\n  type: feedback\n---\nText\n", 1);
        Note(Shop, "MEMORY.md", "- [Old](old.md)\n- [New](new.md)\n", 20);
        var folder = ClaudeMemory.Folder(Shop, _dir);
        var notes = ClaudeMemory.Read(folder);
        Assert.Equal(["MEMORY.md", "new.md", "old.md"], notes.Select(n => n.Name));
        Assert.Equal(["", "feedback", "user"], notes.Select(n => n.Type));
        Assert.Equal("Commit on main", notes[1].Description);
        Assert.Equal((true, 2), (notes[0].Index, notes[0].Lines));
        Assert.Equal(3, ClaudeMemory.Count(folder));
    }

    [Fact]
    public void A_folder_inside_a_repository_uses_the_repositorys_memory_unless_it_has_its_own()
    {
        var app = Directory.CreateDirectory(Path.Combine(Shop, "app")).FullName;
        Directory.CreateDirectory(Path.Combine(Shop, ".git"));
        File.WriteAllText(Path.Combine(Shop, ".git", "HEAD"), "ref: refs/heads/main\n");
        var shared = Note(Shop, "MEMORY.md", "x\n");
        Assert.Equal(Path.GetDirectoryName(shared), ClaudeMemory.Folder(app, _dir));
        var own = Note(app, "MEMORY.md", "x\n");
        Assert.Equal(Path.GetDirectoryName(own), ClaudeMemory.Folder(app, _dir));
    }

    [Fact]
    public void Only_the_start_of_a_long_index_is_loaded()
    {
        Assert.Equal(200, ClaudeMemory.Loaded(Note(Shop, "MEMORY.md", string.Concat(Enumerable.Repeat("- a line\n", 250)))));
        Assert.Equal(25, ClaudeMemory.Loaded(Note(Shop, "MEMORY.md", string.Concat(Enumerable.Repeat(new string('x', 1000) + "\n", 60)))));
        Assert.Equal(2, ClaudeMemory.Loaded(Note(Shop, "MEMORY.md", "a\nb\n")));
    }

    [Fact]
    public void No_folder_gives_no_notes()
    {
        Assert.Empty(ClaudeMemory.Read(ClaudeMemory.Folder(Shop, _dir)));
    }
}
