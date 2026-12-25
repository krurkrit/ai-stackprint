// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Text.Json;

using AiStackprint.Models;
using AiStackprint.Services;

using Xunit;

namespace AiStackprint.Core.Tests;

/// <summary>Find projects: the folders the session logs name, without those in the list or gone.</summary>
public sealed class ProjectFinderTests : IDisposable
{
    private readonly string _dir = Directory.CreateTempSubdirectory("finder-").FullName;

    public void Dispose() => Directory.Delete(_dir, true);

    private string Folder(params string[] parts) => Directory.CreateDirectory(Path.Combine([_dir, "work", .. parts])).FullName;

    private void Log(string app, string name, string cwd, int daysAgo)
    {
        var path = Path.Combine(_dir, app, name.Replace('/', Path.DirectorySeparatorChar));
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, JsonSerializer.Serialize(new { type = "user", cwd }) + "\n");
        File.SetLastWriteTime(path, DateTime.Now.AddDays(-daysAgo));
    }

    [Fact]
    public void Lists_folders_not_in_the_list_with_their_apps_and_marks_the_unlikely_ones()
    {
        string listed = Folder("listed"), inside = Folder("listed", "docs"), shop = Folder("shop"), src = Folder("shop", "src"), once = Folder("once"), gone = Path.Combine(_dir, "work", "gone");
        Log("a", "p/1.jsonl", listed, 1);
        Log("a", "p/2.jsonl", inside, 1);
        Log("a", "p/3.jsonl", inside, 1);
        Log("a", "p/4.jsonl", shop, 9);
        Log("a", "p/5.jsonl", Path.Combine(shop, ".claude", "worktrees", "fix"), 3);   // a worktree is its repository
        Log("a", "p/5/subagents/agent-1.jsonl", shop, 0);                              // not a session of its own
        Log("b", "6.jsonl", shop + Path.DirectorySeparatorChar, 5);
        Log("b", "7.jsonl", src, 6);
        Log("b", "8.jsonl", src, 6);
        Log("b", "9.jsonl", once, 7);
        Log("b", "10.jsonl", gone, 0);
        Log("b", "11.jsonl", gone, 0);
        AppDefinition App(string id) => new() { Id = id, Name = id, Logs = { new LogSource { Path = Path.Combine(_dir, id), Pattern = "*.jsonl", Depth = 3, Format = "claude-session" } } };

        var found = ProjectFinder.Find([App("a"), App("b")], [listed], TestContext.Current.CancellationToken);
        Assert.Equal([inside, shop, src, once], found.Select(f => f.Path));
        Assert.Equal([true, false, true, true], found.Select(f => f.Minor));
        var it = found[1];
        Assert.Equal((3, "a,b"), (it.Sessions, string.Join(',', it.Apps)));
        Assert.Equal(DateTime.Now.AddDays(-3).Date, it.Last.Date);
    }
}
