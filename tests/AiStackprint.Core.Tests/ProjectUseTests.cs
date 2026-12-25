// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Globalization;
using System.Text.Json;

using AiStackprint.Models;
using AiStackprint.Services;

using Xunit;

namespace AiStackprint.Core.Tests;

/// <summary>Which sessions a project counts: by the folder each was started in, sub-agents inside their session.</summary>
public sealed class ProjectUseTests : IDisposable
{
    private readonly string _dir = Directory.CreateTempSubdirectory("project-use-").FullName;
    private readonly AppDefinition _def;
    private string Shop => Path.Combine(_dir, "work", "shop");

    public ProjectUseTests() =>
        _def = new AppDefinition { Id = "demo", Name = "Demo", Logs = { new LogSource { Path = Path.Combine(_dir, "logs"), Pattern = "*.jsonl", Depth = 3, Format = "claude-session" } } };

    public void Dispose() => Directory.Delete(_dir, true);

    private string Log(string name, string cwd, DateTime at, int input = 100, string? later = null)
    {
        var path = Path.Combine(_dir, "logs", name.Replace('/', Path.DirectorySeparatorChar));
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        string Reply(string id, string folder, DateTime time) => JsonSerializer.Serialize(new
        {
            type = "assistant",
            timestamp = time.ToUniversalTime().ToString("O", CultureInfo.InvariantCulture),
            cwd = folder,
            message = new { id, role = "assistant", model = "claude-sonnet-4-5", content = new object[] { new { type = "text", text = "Hi" } }, usage = new { input_tokens = input, output_tokens = 10 } }
        });
        File.WriteAllText(path, Reply("a", cwd, at) + "\n" + (later == null ? "" : Reply("b", later, at.AddMinutes(5)) + "\n"));
        File.SetLastWriteTime(path, at.AddMinutes(5));
        return path;
    }

    private ProjectUse Read(int days = 30, UsageArchive? archive = null, params string[] more) =>
        ProjectUse.Of(Shop, [_def], [Shop, .. more], DateTime.Today.AddDays(1 - days), TestContext.Current.CancellationToken, archive);

    [Fact]
    public void Sessions_started_in_the_project_a_folder_of_it_or_its_worktree_count_and_a_folder_of_the_same_name_does_not()
    {
        var at = DateTime.Now.AddHours(-3);
        var moved = Log("p/one.jsonl", Shop, at, later: Path.Combine(Shop, "src", "app"));   // the agent changed folder: still this project, both replies
        var inside = Log("p/two.jsonl", Path.Combine(Shop, "docs"), at.AddMinutes(1));
        var tree = Log("p/three.jsonl", Path.Combine(Shop, ".claude", "worktrees", "tax"), at.AddMinutes(2));
        Log("p/other.jsonl", Path.Combine(_dir, "elsewhere", "shop"), at);
        Log("p/longer.jsonl", Shop + "-api", at);
        var use = Read();
        Assert.Equal([moved, tree, inside], use.Sessions.Select(s => s.Path));   // the last used first
        Assert.Equal(Path.Combine(Shop, ".claude", "worktrees", "tax"), use.Sessions[1].Folder);
        Assert.Equal([null, "tax", null], use.Sessions.Select(s => s.Worktree));
        Assert.Equal(220, use.Sessions[0].Tokens);
        Assert.Equal(5, use.Sessions[0].Minutes, 1);
        Assert.NotNull(use.Sessions[0].Cost);
    }

    [Fact]
    public void A_session_goes_to_the_nearest_known_project()
    {
        var app = Path.Combine(Shop, "app");
        Log("p/one.jsonl", app, DateTime.Now.AddHours(-1));
        Assert.Single(Read().Sessions);
        Assert.Empty(Read(more: app).Sessions);
    }

    [Fact]
    public void Sub_agents_are_counted_in_their_session()
    {
        var at = DateTime.Now.AddHours(-3);
        var main = Log("p/one.jsonl", Shop, at);
        Log("p/one/subagents/agent-1.jsonl", Path.Combine(_dir, "elsewhere"), at.AddMinutes(1), input: 1000);
        var only = Assert.Single(Read().Sessions);
        Assert.Equal((main, 1120L), (only.Path, only.Tokens));
    }

    [Fact]
    public void Since_keeps_only_the_replies_of_the_period()
    {
        Log("p/new.jsonl", Shop, DateTime.Now.AddHours(-1));
        Log("p/old.jsonl", Shop, DateTime.Now.AddDays(-20));
        var use = Read();
        Assert.Equal(2, use.Sessions.Count);
        Assert.Single(use.Since(DateOnly.FromDateTime(DateTime.Today.AddDays(-6))).Sessions);
    }

    [Fact]
    public void Days_older_than_every_log_come_from_the_archive_which_is_not_written()
    {
        Log("p/new.jsonl", Shop, DateTime.Now.AddHours(-1));
        var archive = new UsageArchive(Path.Combine(_dir, "usage"));
        var old = DateOnly.FromDateTime(DateTime.Today.AddDays(-20));
        archive.Save("demo", new([new(old, "claude-sonnet-4-5", "shop", 7, 0, 0, 0, 0, 1, 0), new(old, "claude-sonnet-4-5", "notes", 9, 0, 0, 0, 0, 1, 0)], 1, 1, false));
        var before = File.ReadAllText(archive.Files()[0]);
        var use = Read(archive: archive);
        Assert.Equal(7, Assert.Single(use.Other).Input);
        Assert.Equal([old], use.Kept);
        Assert.Single(use.Sessions);
        Assert.Equal(before, File.ReadAllText(archive.Files()[0]));
        Assert.Single(archive.Files());
    }
}
